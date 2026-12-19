namespace Agora.Modules.Social.Domain;

public sealed class SocialFollow
{
    public Guid FollowerUserId { get; private set; }

    public SocialAuthorType TargetType { get; private set; }

    public Guid TargetId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    private SocialFollow()
    {
    }

    public SocialFollow(Guid followerUserId, SocialAuthorType targetType, Guid targetId, DateTimeOffset createdAt)
    {
        FollowerUserId = followerUserId;
        TargetType = targetType;
        TargetId = targetId;
        CreatedAt = createdAt;
    }
}
