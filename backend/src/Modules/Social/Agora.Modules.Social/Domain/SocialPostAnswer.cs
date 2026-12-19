namespace Agora.Modules.Social.Domain;

public sealed class SocialPostAnswer
{
    public Guid PostId { get; private set; }

    public Guid UserId { get; private set; }

    public string Content { get; private set; } = string.Empty;

    public int LastScore { get; private set; }

    public int BestScore { get; private set; }

    public int Attempts { get; private set; }

    public string Feedback { get; private set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; private set; }

    private SocialPostAnswer()
    {
    }

    public SocialPostAnswer(Guid postId, Guid userId, string content, int score, string feedback, DateTimeOffset now)
    {
        PostId = postId;
        UserId = userId;
        Content = content;
        LastScore = score;
        BestScore = score;
        Attempts = 1;
        Feedback = feedback;
        UpdatedAt = now;
    }

    public void RecordAttempt(string content, int score, string feedback, DateTimeOffset now)
    {
        Content = content;
        LastScore = score;
        BestScore = Math.Max(BestScore, score);
        Attempts += 1;
        Feedback = feedback;
        UpdatedAt = now;
    }
}
