namespace Agora.Modules.Social.Domain;

public sealed class SocialComment
{
    public Guid Id { get; private set; }

    public Guid PostId { get; private set; }

    public SocialAuthorType AuthorType { get; private set; }

    public Guid AuthorId { get; private set; }

    public Guid? ParentCommentId { get; private set; }

    public string Content { get; private set; } = string.Empty;

    public bool IsAiGenerated { get; private set; }

    public string SourceType { get; private set; } = "original";

    public string Provenance { get; private set; } = "user-original";

    public string ModerationStatus { get; private set; } = "not_reviewed";

    public string? Attribution { get; private set; }

    public string? AiProvider { get; private set; }

    public string? AiModel { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    private SocialComment()
    {
    }

    public SocialComment(
        Guid id,
        Guid postId,
        SocialAuthorType authorType,
        Guid authorId,
        Guid? parentCommentId,
        string content,
        bool isAiGenerated,
        string sourceType,
        string provenance,
        string moderationStatus,
        string? attribution,
        string? aiProvider,
        string? aiModel,
        DateTimeOffset createdAt)
    {
        Id = id;
        PostId = postId;
        AuthorType = authorType;
        AuthorId = authorId;
        ParentCommentId = parentCommentId;
        Content = content;
        IsAiGenerated = isAiGenerated;
        SourceType = sourceType;
        Provenance = provenance;
        ModerationStatus = moderationStatus;
        Attribution = attribution;
        AiProvider = aiProvider;
        AiModel = aiModel;
        CreatedAt = createdAt;
    }
}
