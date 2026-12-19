using Agora.Modules.Knowledge.Application.Abstractions;
using Agora.Modules.Knowledge.Domain;
using Microsoft.EntityFrameworkCore;
using Pgvector;
using Pgvector.EntityFrameworkCore;

namespace Agora.Modules.Knowledge.Infrastructure.Persistence;

internal sealed class KnowledgeRepository(KnowledgeDbContext dbContext) : IKnowledgeRepository
{
    public async Task AddDocumentAsync(KnowledgeDocument document, CancellationToken cancellationToken) =>
        await dbContext.Documents.AddAsync(document, cancellationToken);

    public Task<KnowledgeDocument?> GetDocumentAsync(
        Guid documentId,
        Guid ownerId,
        CancellationToken cancellationToken) =>
        dbContext.Documents
            .Include(document => document.Chunks)
            .SingleOrDefaultAsync(
                document => document.Id == documentId && document.OwnerId == ownerId,
                cancellationToken);

    public Task<KnowledgeDocument?> GetDocumentByIdAsync(Guid documentId, CancellationToken cancellationToken) =>
        dbContext.Documents.SingleOrDefaultAsync(document => document.Id == documentId, cancellationToken);

    public async Task<IReadOnlyList<KnowledgeDocument>> GetDocumentsByOwnerAsync(
        Guid ownerId,
        CancellationToken cancellationToken) =>
        await dbContext.Documents
            .AsNoTracking()
            .Where(document => document.OwnerId == ownerId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<KnowledgeDocument>> GetReadyDocumentsWithChunksAsync(
        Guid ownerId,
        CancellationToken cancellationToken) =>
        await dbContext.Documents
            .AsNoTracking()
            .Include(document => document.Chunks)
            .Where(document => document.OwnerId == ownerId && document.Status == KnowledgeDocumentStatus.Ready)
            .OrderBy(document => document.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<Guid?> GetNextPendingDocumentIdAsync(CancellationToken cancellationToken) =>
        await dbContext.Documents
            .AsNoTracking()
            .Where(document => document.Status == KnowledgeDocumentStatus.Pending)
            .OrderBy(document => document.CreatedAt)
            .Select(document => (Guid?)document.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task RemoveChunksAsync(Guid documentId, CancellationToken cancellationToken)
    {
        var chunks = await dbContext.Chunks
            .Where(chunk => chunk.DocumentId == documentId)
            .ToListAsync(cancellationToken);
        if (chunks.Count > 0)
        {
            dbContext.Chunks.RemoveRange(chunks);
        }
    }

    public async Task AddChunksAsync(IEnumerable<DocumentChunk> chunks, CancellationToken cancellationToken) =>
        await dbContext.Chunks.AddRangeAsync(chunks, cancellationToken);

    public void DiscardPendingChunks()
    {
        var entries = dbContext.ChangeTracker
            .Entries<DocumentChunk>()
            .Where(entry => entry.State != EntityState.Unchanged && entry.State != EntityState.Detached)
            .ToArray();
        foreach (var entry in entries)
        {
            entry.State = EntityState.Detached;
        }
    }

    public void RemoveDocument(KnowledgeDocument document) => dbContext.Documents.Remove(document);

    public async Task RecoverStaleProcessingAsync(TimeSpan maxAge, CancellationToken cancellationToken)
    {
        var cutoff = DateTimeOffset.UtcNow - maxAge;
        var stale = await dbContext.Documents
            .Where(document =>
                document.Status == KnowledgeDocumentStatus.Processing &&
                document.UpdatedAt < cutoff)
            .ToListAsync(cancellationToken);
        if (stale.Count == 0)
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        foreach (var document in stale)
        {
            document.MarkFailed(
                "El procesamiento se interrumpió o superó el tiempo máximo. Puedes reintentarlo o dividir el documento en archivos más ligeros.",
                now);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<KnowledgeSearchMatch>> SearchChunksAsync(
        Guid ownerId,
        Vector queryEmbedding,
        int limit,
        Guid? documentId,
        CancellationToken cancellationToken)
    {
        var isNpgsql = dbContext.Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true;
        if (!isNpgsql)
        {
            return await SearchInMemoryAsync(ownerId, queryEmbedding, limit, documentId, cancellationToken);
        }

        var rows = await dbContext.Chunks
            .AsNoTracking()
            .Where(chunk =>
                chunk.OwnerId == ownerId &&
                chunk.Document.Status == KnowledgeDocumentStatus.Ready &&
                (documentId == null || chunk.DocumentId == documentId.Value))
            .OrderBy(chunk => chunk.Embedding.CosineDistance(queryEmbedding))
            .Take(limit)
            .Select(chunk => new
            {
                chunk.Id,
                chunk.DocumentId,
                DocumentTitle = chunk.Document.Title,
                chunk.Document.OriginalFileName,
                chunk.ChunkIndex,
                chunk.Content,
                Distance = chunk.Embedding.CosineDistance(queryEmbedding),
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new KnowledgeSearchMatch(
                row.Id,
                row.DocumentId,
                row.DocumentTitle,
                row.OriginalFileName,
                row.ChunkIndex,
                row.Content,
                1.0 - row.Distance))
            .ToArray();
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);

    private async Task<IReadOnlyList<KnowledgeSearchMatch>> SearchInMemoryAsync(
        Guid ownerId,
        Vector queryEmbedding,
        int limit,
        Guid? documentId,
        CancellationToken cancellationToken)
    {
        var chunks = await dbContext.Chunks
            .AsNoTracking()
            .Include(chunk => chunk.Document)
            .Where(chunk =>
                chunk.OwnerId == ownerId &&
                chunk.Document.Status == KnowledgeDocumentStatus.Ready &&
                (documentId == null || chunk.DocumentId == documentId.Value))
            .ToListAsync(cancellationToken);

        return chunks
            .Select(chunk => new KnowledgeSearchMatch(
                chunk.Id,
                chunk.DocumentId,
                chunk.Document.Title,
                chunk.Document.OriginalFileName,
                chunk.ChunkIndex,
                chunk.Content,
                CosineSimilarity(chunk.Embedding.ToArray(), queryEmbedding.ToArray())))
            .OrderByDescending(match => match.Score)
            .Take(limit)
            .ToArray();
    }

    private static double CosineSimilarity(float[] left, float[] right)
    {
        if (left.Length == 0 || left.Length != right.Length)
        {
            return 0;
        }

        double dot = 0;
        double leftNorm = 0;
        double rightNorm = 0;
        for (var index = 0; index < left.Length; index++)
        {
            dot += left[index] * right[index];
            leftNorm += left[index] * left[index];
            rightNorm += right[index] * right[index];
        }

        if (leftNorm == 0 || rightNorm == 0)
        {
            return 0;
        }

        return dot / (Math.Sqrt(leftNorm) * Math.Sqrt(rightNorm));
    }
}
