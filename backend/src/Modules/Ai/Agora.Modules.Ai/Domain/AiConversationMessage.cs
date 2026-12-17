namespace Agora.Modules.Ai.Domain;

public sealed class AiConversationMessage
{
    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public Guid CharacterId { get; private set; }

    public AiMessageRole Role { get; private set; }

    public string Content { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    private AiConversationMessage()
    {
    }

    public AiConversationMessage(
        Guid id,
        Guid userId,
        Guid characterId,
        AiMessageRole role,
        string content,
        DateTimeOffset createdAt)
    {
        Id = id;
        UserId = userId;
        CharacterId = characterId;
        Role = role;
        Content = content;
        CreatedAt = createdAt;
    }
}
