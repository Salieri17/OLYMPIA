using Agora.Modules.Knowledge.Application.Abstractions;
using Agora.Modules.Knowledge.Application.Contracts;
using Agora.Modules.Knowledge.Domain;
using Microsoft.Extensions.Options;
using Pgvector;

namespace Agora.Modules.Knowledge.Application;

public sealed record UploadKnowledgeDocumentCommand(
    Guid OwnerId,
    string Author,
    string? Title,
    string? License,
    string FileName,
    string? ContentType,
    long SizeBytes,
    Stream Content);

public sealed record KnowledgeUploadResult(
    KnowledgeDocumentResponse? Document,
    IReadOnlyDictionary<string, string[]> Errors)
{
    public bool Succeeded => Document is not null;

    public static KnowledgeUploadResult Success(KnowledgeDocumentResponse document) =>
        new(document, new Dictionary<string, string[]>());

    public static KnowledgeUploadResult Invalid(IReadOnlyDictionary<string, string[]> errors) =>
        new(null, errors);
}

public sealed record KnowledgeSearchResult(
    SearchKnowledgeResponse? Response,
    IReadOnlyDictionary<string, string[]> Errors)
{
    public bool Succeeded => Response is not null;

    public static KnowledgeSearchResult Success(SearchKnowledgeResponse response) =>
        new(response, new Dictionary<string, string[]>());

    public static KnowledgeSearchResult Invalid(IReadOnlyDictionary<string, string[]> errors) =>
        new(null, errors);
}

public enum KnowledgeRetryStatus
{
    Ok = 0,
    NotFound = 1,
    Conflict = 2,
}

public sealed record KnowledgeRetryResult(
    KnowledgeRetryStatus Status,
    KnowledgeDocumentResponse? Document,
    string? Message)
{
    public bool Succeeded => Status == KnowledgeRetryStatus.Ok;

    public static KnowledgeRetryResult Ok(KnowledgeDocumentResponse document) =>
        new(KnowledgeRetryStatus.Ok, document, null);

    public static KnowledgeRetryResult NotFound() =>
        new(KnowledgeRetryStatus.NotFound, null, "Documento no encontrado.");

    public static KnowledgeRetryResult Conflict(string message) =>
        new(KnowledgeRetryStatus.Conflict, null, message);
}

public sealed class KnowledgeService(
    IKnowledgeRepository repository,
    IDocumentStorage storage,
    IEmbeddingProvider embeddingProvider,
    TimeProvider timeProvider,
    IOptions<KnowledgeOptions> options,
    IEnumerable<IKnowledgeDocumentCleanupHandler> cleanupHandlers) : IKnowledgeContextService, IKnowledgeLessonSource
{
    private readonly long _maxFileSizeBytes = options.Value.MaxFileSizeBytes > 0
        ? options.Value.MaxFileSizeBytes
        : KnowledgeLimits.DefaultMaxFileSizeBytes;

    public async Task<KnowledgeUploadResult> UploadAsync(
        UploadKnowledgeDocumentCommand command,
        CancellationToken cancellationToken)
    {
        var errors = ValidateUpload(command, _maxFileSizeBytes);
        if (errors.Count > 0)
        {
            return KnowledgeUploadResult.Invalid(errors);
        }

        var fileName = Path.GetFileName(command.FileName.Trim());
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        var contentType = KnowledgeLimits.AllowedExtensions[extension];
        var title = (string.IsNullOrWhiteSpace(command.Title)
                ? Path.GetFileNameWithoutExtension(fileName)
                : command.Title.Trim())
            .Trim();
        var license = string.IsNullOrWhiteSpace(command.License)
            ? "private-use"
            : command.License.Trim();

        var documentId = Guid.NewGuid();
        string storageKey;
        try
        {
            storageKey = await storage.SaveAsync(command.OwnerId, documentId, command.Content, cancellationToken);
        }
        catch (Exception)
        {
            return KnowledgeUploadResult.Invalid(new Dictionary<string, string[]>
            {
                ["file"] = ["No se pudo almacenar el archivo. Inténtalo de nuevo."],
            });
        }

        var now = timeProvider.GetUtcNow();
        var document = new KnowledgeDocument(
            documentId,
            command.OwnerId,
            title,
            fileName,
            contentType,
            command.SizeBytes,
            storageKey,
            command.Author,
            license,
            now);

        try
        {
            await repository.AddDocumentAsync(document, cancellationToken);
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            try
            {
                await storage.DeleteAsync(command.OwnerId, storageKey, CancellationToken.None);
            }
            catch
            {
                // Se prioriza propagar el fallo original de persistencia.
            }

            throw;
        }

        return KnowledgeUploadResult.Success(MapDocument(document));
    }

    public async Task<IReadOnlyList<KnowledgeDocumentResponse>> GetDocumentsAsync(
        Guid ownerId,
        CancellationToken cancellationToken)
    {
        var documents = await repository.GetDocumentsByOwnerAsync(ownerId, cancellationToken);
        return documents
            .OrderByDescending(document => document.CreatedAt)
            .Select(MapDocument)
            .ToArray();
    }

    public async Task<IReadOnlyList<KnowledgeLessonDocument>> GetReadyDocumentsAsync(
        Guid ownerId,
        CancellationToken cancellationToken)
    {
        var documents = await repository.GetReadyDocumentsWithChunksAsync(ownerId, cancellationToken);
        return documents
            .Select(document => new KnowledgeLessonDocument(
                document.Id,
                document.Title,
                document.OriginalFileName,
                document.CreatedAt,
                document.Chunks
                    .OrderBy(chunk => chunk.ChunkIndex)
                    .Select(chunk => new KnowledgeLessonChunk(chunk.Id, chunk.ChunkIndex, chunk.Content))
                    .ToArray()))
            .Where(document => document.Chunks.Count > 0)
            .ToArray();
    }

    public async Task<KnowledgeDocumentResponse?> GetDocumentAsync(
        Guid ownerId,
        Guid documentId,
        CancellationToken cancellationToken)
    {
        var document = await repository.GetDocumentAsync(documentId, ownerId, cancellationToken);
        return document is null ? null : MapDocument(document);
    }

    public async Task<KnowledgeRetryResult> RetryAsync(
        Guid ownerId,
        Guid documentId,
        CancellationToken cancellationToken)
    {
        var document = await repository.GetDocumentAsync(documentId, ownerId, cancellationToken);
        if (document is null)
        {
            return KnowledgeRetryResult.NotFound();
        }

        if (document.Status != KnowledgeDocumentStatus.Failed)
        {
            return KnowledgeRetryResult.Conflict("Solo se pueden reintentar documentos que hayan fallado.");
        }

        document.MarkPending(timeProvider.GetUtcNow());
        await repository.SaveChangesAsync(cancellationToken);
        return KnowledgeRetryResult.Ok(MapDocument(document));
    }

    public async Task<bool> DeleteAsync(
        Guid ownerId,
        Guid documentId,
        CancellationToken cancellationToken)
    {
        var document = await repository.GetDocumentAsync(documentId, ownerId, cancellationToken);
        if (document is null)
        {
            return false;
        }

        foreach (var handler in cleanupHandlers)
        {
            await handler.OnDocumentDeletedAsync(ownerId, document.Id, cancellationToken);
        }

        repository.RemoveDocument(document);
        await repository.SaveChangesAsync(cancellationToken);
        await storage.DeleteAsync(ownerId, document.StorageKey, cancellationToken);
        return true;
    }

    public async Task<KnowledgeSearchResult> SearchAsync(
        Guid ownerId,
        SearchKnowledgeRequest request,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        var query = request.Query?.Trim();
        if (string.IsNullOrWhiteSpace(query))
        {
            errors["query"] = ["La consulta de búsqueda es obligatoria."];
        }
        else if (query.Length > KnowledgeLimits.MaxQueryLength)
        {
            errors["query"] = [$"La consulta no puede superar los {KnowledgeLimits.MaxQueryLength} caracteres."];
        }

        var limit = request.Limit ?? KnowledgeLimits.DefaultSearchLimit;
        if (limit is < 1 or > KnowledgeLimits.MaxSearchLimit)
        {
            errors["limit"] = [$"El límite debe estar entre 1 y {KnowledgeLimits.MaxSearchLimit}."];
        }

        if (errors.Count > 0)
        {
            return KnowledgeSearchResult.Invalid(errors);
        }

        var embedding = await embeddingProvider.EmbedAsync(query!, cancellationToken);
        var matches = await repository.SearchChunksAsync(
            ownerId,
            new Vector(embedding),
            limit,
            request.DocumentId,
            cancellationToken);

        var results = matches
            .Select(match => new SearchResultResponse(
                match.ChunkId,
                match.DocumentId,
                match.DocumentTitle,
                match.OriginalFileName,
                match.ChunkIndex,
                match.Content,
                Math.Round(match.Score, 4)))
            .ToArray();

        return KnowledgeSearchResult.Success(new SearchKnowledgeResponse(query!, results));
    }

    private static Dictionary<string, string[]> ValidateUpload(
        UploadKnowledgeDocumentCommand command,
        long maxFileSizeBytes)
    {
        var errors = new Dictionary<string, string[]>();

        var fileName = command.FileName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(fileName))
        {
            errors["file"] = ["Debes seleccionar un archivo."];
        }
        else
        {
            if (fileName.Length > 255)
            {
                errors["file"] = ["El nombre del archivo es demasiado largo."];
            }
            else
            {
                var extension = Path.GetExtension(fileName);
                if (!KnowledgeLimits.AllowedExtensions.ContainsKey(extension))
                {
                    errors["file"] = ["Formato no admitido. Usa TXT, MD o PDF."];
                }
            }
        }

        if (command.SizeBytes <= 0)
        {
            errors["file"] = ["El archivo está vacío."];
        }
        else if (command.SizeBytes > maxFileSizeBytes)
        {
            errors["file"] =
                [$"El archivo supera el tamaño máximo de {maxFileSizeBytes / (1024 * 1024)} MB."];
        }

        if (command.Title is { Length: > KnowledgeLimits.MaxTitleLength })
        {
            errors["title"] = [$"El título no puede superar los {KnowledgeLimits.MaxTitleLength} caracteres."];
        }

        if (command.License is { Length: > KnowledgeLimits.MaxLicenseLength })
        {
            errors["license"] = [$"La licencia no puede superar los {KnowledgeLimits.MaxLicenseLength} caracteres."];
        }

        return errors;
    }

    private static KnowledgeDocumentResponse MapDocument(KnowledgeDocument document) =>
        new(
            document.Id,
            document.Title,
            document.OriginalFileName,
            document.ContentType,
            document.SizeBytes,
            document.Status.ToString().ToLowerInvariant(),
            document.FailureReason,
            document.ExtractedCharacterCount,
            document.ChunkCount,
            document.EmbeddingModel,
            document.SourceType == KnowledgeSourceType.UserUpload ? "user-upload" : "unknown",
            document.Privacy == KnowledgePrivacy.Private ? "private" : "unknown",
            document.License,
            document.Permissions,
            document.Provenance,
            document.ModerationStatus,
            document.Author,
            document.CreatedAt,
            document.UpdatedAt,
            document.ProcessedAt);
}
