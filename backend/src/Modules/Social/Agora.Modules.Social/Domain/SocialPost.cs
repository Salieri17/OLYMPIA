namespace Agora.Modules.Social.Domain;

public sealed class SocialPost
{
    public Guid Id { get; private set; }

    public SocialAuthorType AuthorType { get; private set; }

    public Guid AuthorId { get; private set; }

    public Guid OwnerId { get; private set; }

    public string Content { get; private set; } = string.Empty;

    public SocialPostVisibility Visibility { get; private set; }

    /// <summary>Temas normalizados separados por coma (etiquetas breves para personalización).</summary>
    public string Topics { get; private set; } = string.Empty;

    public bool IsAiGenerated { get; private set; }

    public string SourceType { get; private set; } = string.Empty;

    public string Provenance { get; private set; } = string.Empty;

    public string License { get; private set; } = string.Empty;

    public string Permissions { get; private set; } = string.Empty;

    public string ModerationStatus { get; private set; } = "not_reviewed";

    public string? Attribution { get; private set; }

    public string? AiProvider { get; private set; }

    public string? AiModel { get; private set; }

    public string Kind { get; private set; } = SocialPostKinds.Discussion;

    public Guid? LessonId { get; private set; }

    public int SortOrder { get; private set; }

    public string? AnswerPrompt { get; private set; }

    public string? ReferenceAnswer { get; private set; }

    public string? KeyConcepts { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private SocialPost()
    {
    }

    public SocialPost(
        Guid id,
        SocialAuthorType authorType,
        Guid authorId,
        string content,
        SocialPostVisibility visibility,
        IReadOnlyList<string> topics,
        bool isAiGenerated,
        string sourceType,
        string provenance,
        string license,
        string permissions,
        string moderationStatus,
        string? attribution,
        string? aiProvider,
        string? aiModel,
        DateTimeOffset createdAt,
        string kind = SocialPostKinds.Discussion,
        Guid? lessonId = null,
        int sortOrder = 0,
        string? answerPrompt = null,
        string? referenceAnswer = null,
        string? keyConcepts = null,
        Guid? ownerId = null)
    {
        Id = id;
        AuthorType = authorType;
        AuthorId = authorId;
        OwnerId = ownerId ?? authorId;
        Content = content;
        Visibility = visibility;
        Topics = string.Join(',', topics);
        IsAiGenerated = isAiGenerated;
        SourceType = sourceType;
        Provenance = provenance;
        License = license;
        Permissions = permissions;
        ModerationStatus = moderationStatus;
        Attribution = attribution;
        AiProvider = aiProvider;
        AiModel = aiModel;
        Kind = kind;
        LessonId = lessonId;
        SortOrder = sortOrder;
        AnswerPrompt = answerPrompt;
        ReferenceAnswer = referenceAnswer;
        KeyConcepts = keyConcepts;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public IReadOnlyList<string> GetTopics() =>
        string.IsNullOrWhiteSpace(Topics)
            ? []
            : Topics.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
