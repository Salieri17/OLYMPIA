using Agora.Modules.Knowledge.Application.Abstractions;
using Agora.Modules.Knowledge.Domain;
using Microsoft.Extensions.Logging;
using Pgvector;

namespace Agora.Modules.Knowledge.Application;

public sealed class DocumentProcessor(
    IKnowledgeRepository repository,
    IDocumentStorage storage,
    ITextExtractor textExtractor,
    IEmbeddingProvider embeddingProvider,
    TextChunker chunker,
    TimeProvider timeProvider,
    ILogger<DocumentProcessor> logger)
{
    public async Task ProcessAsync(Guid documentId, CancellationToken cancellationToken)
    {
        var document = await repository.GetDocumentByIdAsync(documentId, cancellationToken);
        if (document is null || document.Status == KnowledgeDocumentStatus.Ready)
        {
            return;
        }

        document.MarkProcessing(timeProvider.GetUtcNow());
        await repository.SaveChangesAsync(cancellationToken);

        try
        {
            string extractedText;
            await using (var content = await storage.OpenReadAsync(document.OwnerId, document.StorageKey, cancellationToken))
            {
                extractedText = await textExtractor
                    .ExtractAsync(content, document.OriginalFileName, cancellationToken)
                    .WaitAsync(TimeSpan.FromSeconds(120), cancellationToken);
            }

            if (string.IsNullOrWhiteSpace(extractedText))
            {
                throw new InvalidOperationException("El documento no contiene texto extraíble.");
            }

            var normalizedText = TextSanitizer.Sanitize(extractedText).Trim();
            if (string.IsNullOrWhiteSpace(normalizedText))
            {
                throw new InvalidOperationException("El documento no contiene texto extraíble.");
            }
            var chunkTexts = chunker.Chunk(normalizedText);
            if (chunkTexts.Count == 0)
            {
                throw new InvalidOperationException("El documento no contiene texto extraíble.");
            }

            var now = timeProvider.GetUtcNow();
            var chunks = new List<DocumentChunk>(chunkTexts.Count);
            for (var index = 0; index < chunkTexts.Count; index++)
            {
                var embedding = await embeddingProvider.EmbedAsync(chunkTexts[index], cancellationToken);
                chunks.Add(new DocumentChunk(
                    Guid.NewGuid(),
                    document.Id,
                    document.OwnerId,
                    index,
                    chunkTexts[index],
                    new Vector(embedding),
                    now));
            }

            await repository.RemoveChunksAsync(document.Id, cancellationToken);
            await repository.AddChunksAsync(chunks, cancellationToken);
            document.MarkReady(normalizedText.Length, chunks.Count, embeddingProvider.ModelId, now);
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Fallo al procesar el documento {DocumentId}", document.Id);
            repository.DiscardPendingChunks();
            var reason = exception is TimeoutException
                ? "El documento tardó demasiado en extraerse. Puedes reintentarlo o dividirlo en archivos más ligeros."
                : "No se pudo extraer ni indexar el texto del documento. Puedes reintentarlo o volver a subirlo.";
            document.MarkFailed(reason, timeProvider.GetUtcNow());
            await repository.SaveChangesAsync(CancellationToken.None);
        }
    }
}
