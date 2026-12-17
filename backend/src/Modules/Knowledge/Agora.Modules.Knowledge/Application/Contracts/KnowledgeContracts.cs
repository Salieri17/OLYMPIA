namespace Agora.Modules.Knowledge.Application.Contracts;

public sealed record KnowledgeDocumentResponse(
    Guid Id,
    string Title,
    string OriginalFileName,
    string ContentType,
    long SizeBytes,
    string Status,
    string? FailureReason,
    int ExtractedCharacterCount,
    int ChunkCount,
    string? EmbeddingModel,
    string SourceType,
    string Privacy,
    string License,
    string Permissions,
    string Provenance,
    string ModerationStatus,
    string Author,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? ProcessedAt);

public sealed record SearchKnowledgeRequest(string? Query, int? Limit)
{
    public Guid? DocumentId { get; init; }
}

public sealed record SearchResultResponse(
    Guid ChunkId,
    Guid DocumentId,
    string DocumentTitle,
    string OriginalFileName,
    int ChunkIndex,
    string Content,
    double Score);

public sealed record SearchKnowledgeResponse(
    string Query,
    IReadOnlyList<SearchResultResponse> Results);
