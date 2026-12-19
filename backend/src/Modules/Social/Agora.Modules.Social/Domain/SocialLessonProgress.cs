namespace Agora.Modules.Social.Domain;

public sealed class SocialLessonProgress
{
    public const int CompletionThreshold = 70;

    public Guid LessonId { get; private set; }

    public Guid UserId { get; private set; }

    public int Score { get; private set; }

    public int Attempts { get; private set; }

    public bool Completed { get; private set; }

    public DateTimeOffset? CompletedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private SocialLessonProgress()
    {
    }

    public SocialLessonProgress(Guid lessonId, Guid userId, DateTimeOffset createdAt)
    {
        LessonId = lessonId;
        UserId = userId;
        UpdatedAt = createdAt;
    }

    public bool RecordEvaluation(int score, int attempts, DateTimeOffset now)
    {
        var wasCompleted = Completed;
        Score = Math.Clamp(score, 0, 100);
        Attempts = Math.Max(Attempts, attempts);
        Completed = Score >= CompletionThreshold;
        if (Completed && !CompletedAt.HasValue)
        {
            CompletedAt = now;
        }

        UpdatedAt = now;
        return Completed && !wasCompleted;
    }
}
