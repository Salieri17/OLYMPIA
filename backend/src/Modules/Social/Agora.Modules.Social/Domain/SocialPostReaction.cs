namespace Agora.Modules.Social.Domain;

public sealed class SocialPostReaction
{
    public Guid PostId { get; private set; }

    public SocialAuthorType ActorType { get; private set; }

    public Guid ActorId { get; private set; }

    public SocialReactionType Type { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    private SocialPostReaction()
    {
    }

    public SocialPostReaction(
        Guid postId,
        SocialAuthorType actorType,
        Guid actorId,
        SocialReactionType type,
        DateTimeOffset createdAt)
    {
        PostId = postId;
        ActorType = actorType;
        ActorId = actorId;
        Type = type;
        CreatedAt = createdAt;
    }

    public void ChangeType(SocialReactionType type) => Type = type;
}
