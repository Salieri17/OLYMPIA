namespace Agora.Modules.Knowledge.Application.Abstractions;

public sealed record KnowledgeLessonChunk(Guid ChunkId, int ChunkIndex, string Content);

public sealed record KnowledgeLessonDocument(
    Guid DocumentId,
    string Title,
    string OriginalFileName,
    DateTimeOffset CreatedAt,
    IReadOnlyList<KnowledgeLessonChunk> Chunks);

/// <summary>
/// Contrato de lectura que permite al feed generar lecciones y publicaciones privadas
/// a partir de documentos privados ya procesados del propietario, sin exponer el
/// contenido a otros usuarios ni compartir tablas entre módulos.
/// </summary>
public interface IKnowledgeLessonSource
{
    Task<IReadOnlyList<KnowledgeLessonDocument>> GetReadyDocumentsAsync(
        Guid ownerId,
        CancellationToken cancellationToken);
}

/// <summary>
/// Permite que otros módulos (por ejemplo Social) limpien datos derivados cuando
/// el propietario elimina un documento privado.
/// </summary>
public interface IKnowledgeDocumentCleanupHandler
{
    Task OnDocumentDeletedAsync(
        Guid ownerId,
        Guid documentId,
        CancellationToken cancellationToken);
}
