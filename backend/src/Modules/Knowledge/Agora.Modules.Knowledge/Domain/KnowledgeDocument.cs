namespace Agora.Modules.Knowledge.Domain;

public sealed class KnowledgeDocument
{
    public Guid Id { get; private set; }

    public Guid OwnerId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string OriginalFileName { get; private set; } = string.Empty;

    public string ContentType { get; private set; } = string.Empty;

    public long SizeBytes { get; private set; }

    public string StorageKey { get; private set; } = string.Empty;

    public KnowledgeDocumentStatus Status { get; private set; }

    public string? FailureReason { get; private set; }

    public int ExtractedCharacterCount { get; private set; }

    public int ChunkCount { get; private set; }

    public string? EmbeddingModel { get; private set; }

    public KnowledgeSourceType SourceType { get; private set; }

    public KnowledgePrivacy Privacy { get; private set; }

    public string License { get; private set; } = "private-use";

    public string Permissions { get; private set; } = "owner-only";

    public string Provenance { get; private set; } = "upload";

    public string ModerationStatus { get; private set; } = "not-required";

    public string Author { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public DateTimeOffset? ProcessedAt { get; private set; }

    public List<DocumentChunk> Chunks { get; private set; } = [];

    private KnowledgeDocument()
    {
    }

    public KnowledgeDocument(
        Guid id,
        Guid ownerId,
        string title,
        string originalFileName,
        string contentType,
        long sizeBytes,
        string storageKey,
        string author,
        string license,
        DateTimeOffset createdAt)
    {
        Id = id;
        OwnerId = ownerId;
        Title = title;
        OriginalFileName = originalFileName;
        ContentType = contentType;
        SizeBytes = sizeBytes;
        StorageKey = storageKey;
        Author = author;
        License = license;
        SourceType = KnowledgeSourceType.UserUpload;
        Privacy = KnowledgePrivacy.Private;
        Permissions = "owner-only";
        Provenance = "upload";
        ModerationStatus = "not-required";
        Status = KnowledgeDocumentStatus.Pending;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public void MarkProcessing(DateTimeOffset now)
    {
        Status = KnowledgeDocumentStatus.Processing;
        FailureReason = null;
        UpdatedAt = now;
    }

    public void MarkReady(
        int extractedCharacterCount,
        int chunkCount,
        string embeddingModel,
        DateTimeOffset now)
    {
        Status = KnowledgeDocumentStatus.Ready;
        FailureReason = null;
        ExtractedCharacterCount = extractedCharacterCount;
        ChunkCount = chunkCount;
        EmbeddingModel = embeddingModel;
        ProcessedAt = now;
        UpdatedAt = now;
    }

    public void MarkFailed(string reason, DateTimeOffset now)
    {
        Status = KnowledgeDocumentStatus.Failed;
        FailureReason = reason.Length > 500 ? reason[..500] : reason;
        UpdatedAt = now;
    }

    public void MarkPending(DateTimeOffset now)
    {
        Status = KnowledgeDocumentStatus.Pending;
        FailureReason = null;
        ExtractedCharacterCount = 0;
        ChunkCount = 0;
        EmbeddingModel = null;
        ProcessedAt = null;
        UpdatedAt = now;
    }
}
