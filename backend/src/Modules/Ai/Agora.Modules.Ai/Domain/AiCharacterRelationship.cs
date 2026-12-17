namespace Agora.Modules.Ai.Domain;

public sealed class AiCharacterRelationship
{
    public Guid UserId { get; private set; }

    public Guid CharacterId { get; private set; }

    public int Familiarity { get; private set; }

    public int InteractionCount { get; private set; }

    public DateTimeOffset? LastInteractionAt { get; private set; }

    private AiCharacterRelationship()
    {
    }

    public AiCharacterRelationship(Guid userId, Guid characterId)
    {
        UserId = userId;
        CharacterId = characterId;
    }

    public void RegisterInteraction(DateTimeOffset timestamp)
    {
        InteractionCount += 1;
        Familiarity = Math.Min(100, Familiarity + 2);
        LastInteractionAt = timestamp;
    }

    public string GetLevel()
    {
        if (InteractionCount == 0)
        {
            return "nuevo";
        }

        if (InteractionCount < 5)
        {
            return "conocido";
        }

        if (InteractionCount < 15)
        {
            return "cercano";
        }

        return "de-confianza";
    }
}
