namespace Agora.Modules.Social.Domain;

public sealed class SocialSavedPost
{
    public Guid PostId { get; private set; }

    public Guid UserId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    private SocialSavedPost()
    {
    }

    public SocialSavedPost(Guid postId, Guid userId, DateTimeOffset createdAt)
    {
        PostId = postId;
        UserId = userId;
        CreatedAt = createdAt;
    }
}
