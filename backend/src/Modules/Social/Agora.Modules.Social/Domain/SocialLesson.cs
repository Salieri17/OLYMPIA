namespace Agora.Modules.Social.Domain;

public sealed class SocialLesson
{
    public Guid Id { get; private set; }

    public Guid OwnerId { get; private set; }

    public Guid DocumentId { get; private set; }

    public int LessonNumber { get; private set; }

    public string DocumentTitle { get; private set; } = string.Empty;

    public string Title { get; private set; } = string.Empty;

    public string TopicKey { get; private set; } = string.Empty;

    public string KeywordsCsv { get; private set; } = string.Empty;

    public string SourceExcerpt { get; private set; } = string.Empty;

    public int StartChunkIndex { get; private set; }

    public int EndChunkIndex { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private SocialLesson()
    {
    }

    public SocialLesson(
        Guid id,
        Guid ownerId,
        Guid documentId,
        int lessonNumber,
        string documentTitle,
        string title,
        string topicKey,
        IReadOnlyList<string> keywords,
        string sourceExcerpt,
        int startChunkIndex,
        int endChunkIndex,
        DateTimeOffset createdAt)
    {
        Id = id;
        OwnerId = ownerId;
        DocumentId = documentId;
        LessonNumber = lessonNumber;
        DocumentTitle = documentTitle;
        Title = title;
        TopicKey = topicKey;
        KeywordsCsv = string.Join(',', keywords);
        SourceExcerpt = sourceExcerpt;
        StartChunkIndex = startChunkIndex;
        EndChunkIndex = endChunkIndex;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public IReadOnlyList<string> GetKeywords() =>
        string.IsNullOrWhiteSpace(KeywordsCsv)
            ? []
            : KeywordsCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public bool Matches(
        string documentTitle,
        string title,
        string topicKey,
        IReadOnlyList<string> keywords,
        string sourceExcerpt,
        int startChunkIndex,
        int endChunkIndex) =>
        string.Equals(DocumentTitle, documentTitle, StringComparison.Ordinal) &&
        string.Equals(Title, title, StringComparison.Ordinal) &&
        string.Equals(TopicKey, topicKey, StringComparison.Ordinal) &&
        GetKeywords().SequenceEqual(keywords, StringComparer.Ordinal) &&
        string.Equals(SourceExcerpt, sourceExcerpt, StringComparison.Ordinal) &&
        StartChunkIndex == startChunkIndex &&
        EndChunkIndex == endChunkIndex;

    public void UpdateMetadata(
        string documentTitle,
        string title,
        string topicKey,
        IReadOnlyList<string> keywords,
        string sourceExcerpt,
        int startChunkIndex,
        int endChunkIndex,
        DateTimeOffset updatedAt)
    {
        DocumentTitle = documentTitle;
        Title = title;
        TopicKey = topicKey;
        KeywordsCsv = string.Join(',', keywords);
        SourceExcerpt = sourceExcerpt;
        StartChunkIndex = startChunkIndex;
        EndChunkIndex = endChunkIndex;
        UpdatedAt = updatedAt;
    }
}
