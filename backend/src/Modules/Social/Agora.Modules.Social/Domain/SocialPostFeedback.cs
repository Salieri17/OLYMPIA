namespace Agora.Modules.Social.Domain;

public sealed class SocialPostFeedback
{
    public Guid PostId { get; private set; }

    public Guid UserId { get; private set; }

    public SocialFeedbackSignal Signal { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private SocialPostFeedback()
    {
    }

    public SocialPostFeedback(Guid postId, Guid userId, SocialFeedbackSignal signal, DateTimeOffset createdAt)
    {
        PostId = postId;
        UserId = userId;
        Signal = signal;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public void ChangeSignal(SocialFeedbackSignal signal, DateTimeOffset updatedAt)
    {
        Signal = signal;
        UpdatedAt = updatedAt;
    }
}
