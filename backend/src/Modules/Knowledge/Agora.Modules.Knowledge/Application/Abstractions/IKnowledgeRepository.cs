using Agora.Modules.Knowledge.Domain;
using Pgvector;

namespace Agora.Modules.Knowledge.Application.Abstractions;

public sealed record KnowledgeSearchMatch(
    Guid ChunkId,
    Guid DocumentId,
    string DocumentTitle,
    string OriginalFileName,
    int ChunkIndex,
    string Content,
    double Score);

public interface IKnowledgeRepository
{
    Task AddDocumentAsync(KnowledgeDocument document, CancellationToken cancellationToken);

    Task<KnowledgeDocument?> GetDocumentAsync(Guid documentId, Guid ownerId, CancellationToken cancellationToken);

    Task<KnowledgeDocument?> GetDocumentByIdAsync(Guid documentId, CancellationToken cancellationToken);

    Task<IReadOnlyList<KnowledgeDocument>> GetDocumentsByOwnerAsync(
        Guid ownerId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<KnowledgeDocument>> GetReadyDocumentsWithChunksAsync(
        Guid ownerId,
        CancellationToken cancellationToken);

    Task<Guid?> GetNextPendingDocumentIdAsync(CancellationToken cancellationToken);

    Task RemoveChunksAsync(Guid documentId, CancellationToken cancellationToken);

    Task AddChunksAsync(IEnumerable<DocumentChunk> chunks, CancellationToken cancellationToken);

    /// <summary>Descarta cambios pendientes de fragmentos tras un fallo al guardar.</summary>
    void DiscardPendingChunks();

    void RemoveDocument(KnowledgeDocument document);

    Task RecoverStaleProcessingAsync(TimeSpan maxAge, CancellationToken cancellationToken);

    Task<IReadOnlyList<KnowledgeSearchMatch>> SearchChunksAsync(
        Guid ownerId,
        Vector queryEmbedding,
        int limit,
        Guid? documentId,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
