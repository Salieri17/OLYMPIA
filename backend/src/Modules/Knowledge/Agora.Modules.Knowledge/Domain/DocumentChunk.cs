using Pgvector;

namespace Agora.Modules.Knowledge.Domain;

public sealed class DocumentChunk
{
    public Guid Id { get; private set; }

    public Guid DocumentId { get; private set; }

    public Guid OwnerId { get; private set; }

    public int ChunkIndex { get; private set; }

    public string Content { get; private set; } = string.Empty;

    public int CharacterCount { get; private set; }

    public Vector Embedding { get; private set; } = new(new float[384]);

    public DateTimeOffset CreatedAt { get; private set; }

    public KnowledgeDocument Document { get; private set; } = null!;

    private DocumentChunk()
    {
    }

    public DocumentChunk(
        Guid id,
        Guid documentId,
        Guid ownerId,
        int chunkIndex,
        string content,
        Vector embedding,
        DateTimeOffset createdAt)
    {
        Id = id;
        DocumentId = documentId;
        OwnerId = ownerId;
        ChunkIndex = chunkIndex;
        Content = content;
        CharacterCount = content.Length;
        Embedding = embedding;
        CreatedAt = createdAt;
    }
}
