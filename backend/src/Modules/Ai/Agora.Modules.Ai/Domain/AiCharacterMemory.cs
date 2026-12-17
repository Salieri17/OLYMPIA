namespace Agora.Modules.Ai.Domain;

public sealed class AiCharacterMemory
{
    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public Guid CharacterId { get; private set; }

    public string Summary { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    private AiCharacterMemory()
    {
    }

    public AiCharacterMemory(Guid id, Guid userId, Guid characterId, string summary, DateTimeOffset createdAt)
    {
        Id = id;
        UserId = userId;
        CharacterId = characterId;
        Summary = summary;
        CreatedAt = createdAt;
    }
}
