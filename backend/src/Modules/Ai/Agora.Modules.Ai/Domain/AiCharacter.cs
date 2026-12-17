namespace Agora.Modules.Ai.Domain;

public sealed class AiCharacter
{
    public Guid Id { get; private set; }

    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public string Role { get; private set; } = string.Empty;

    public string Tagline { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public string Personality { get; private set; } = string.Empty;

    public string SpeakingStyle { get; private set; } = string.Empty;

    public string Greeting { get; private set; } = string.Empty;

    public string CanonicalRelations { get; private set; } = string.Empty;

    public string VisualShape { get; private set; } = string.Empty;

    public string AccentColor { get; private set; } = string.Empty;

    public string SecondaryColor { get; private set; } = string.Empty;

    public string Motif { get; private set; } = string.Empty;

    public int Age { get; private set; }

    public string BodyCode { get; private set; } = "body-round";

    public string FaceCode { get; private set; } = "face-smile";

    public string OutfitCode { get; private set; } = "outfit-explorer";

    public string? HatCode { get; private set; }

    public string? AccessoryCode { get; private set; }

    public string? BackpackCode { get; private set; }

    public string? EffectCode { get; private set; }

    public string BodyColor { get; private set; } = "#6C4DF6";

    public string OutfitColor { get; private set; } = "#C8F169";

    public string Material { get; private set; } = "matte";

    public string Animation { get; private set; } = "idle";

    public int SortOrder { get; private set; }

    public bool IsPublished { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    private AiCharacter()
    {
    }

    public AiCharacter(
        Guid id,
        string code,
        string name,
        string role,
        string tagline,
        string description,
        string personality,
        string speakingStyle,
        string greeting,
        string canonicalRelations,
        string visualShape,
        string accentColor,
        string secondaryColor,
        string motif,
        int sortOrder,
        bool isPublished,
        DateTimeOffset createdAt)
    {
        Id = id;
        Code = code;
        Name = name;
        Role = role;
        Tagline = tagline;
        Description = description;
        Personality = personality;
        SpeakingStyle = speakingStyle;
        Greeting = greeting;
        CanonicalRelations = canonicalRelations;
        VisualShape = visualShape;
        AccentColor = accentColor;
        SecondaryColor = secondaryColor;
        Motif = motif;
        SortOrder = sortOrder;
        IsPublished = isPublished;
        CreatedAt = createdAt;
    }

    public AiCharacter ConfigureAvatar(
        int age,
        string bodyCode,
        string faceCode,
        string outfitCode,
        string? hatCode,
        string? accessoryCode,
        string? backpackCode,
        string? effectCode,
        string bodyColor,
        string outfitColor,
        string material,
        string animation)
    {
        Age = age;
        BodyCode = bodyCode;
        FaceCode = faceCode;
        OutfitCode = outfitCode;
        HatCode = hatCode;
        AccessoryCode = accessoryCode;
        BackpackCode = backpackCode;
        EffectCode = effectCode;
        BodyColor = bodyColor;
        OutfitColor = outfitColor;
        Material = material;
        Animation = animation;
        return this;
    }

    public void SyncCanonicalFrom(AiCharacter source)
    {
        Name = source.Name;
        Role = source.Role;
        Tagline = source.Tagline;
        Description = source.Description;
        Personality = source.Personality;
        SpeakingStyle = source.SpeakingStyle;
        Greeting = source.Greeting;
        CanonicalRelations = source.CanonicalRelations;
        VisualShape = source.VisualShape;
        AccentColor = source.AccentColor;
        SecondaryColor = source.SecondaryColor;
        Motif = source.Motif;
        Age = source.Age;
        BodyCode = source.BodyCode;
        FaceCode = source.FaceCode;
        OutfitCode = source.OutfitCode;
        HatCode = source.HatCode;
        AccessoryCode = source.AccessoryCode;
        BackpackCode = source.BackpackCode;
        EffectCode = source.EffectCode;
        BodyColor = source.BodyColor;
        OutfitColor = source.OutfitColor;
        Material = source.Material;
        Animation = source.Animation;
        SortOrder = source.SortOrder;
        IsPublished = source.IsPublished;
    }
}
