namespace Agora.Modules.Avatar.Domain;

public static class AvatarOptions
{
    public static readonly IReadOnlyList<string> Palette =
    [
        "#6C4DF6",
        "#FF8B7B",
        "#C8F169",
        "#8ED8FF",
        "#7DE3C3",
        "#F6C453",
        "#FDFBFF",
        "#2D2A45",
    ];

    public const string DefaultBodyCode = "body-round";
    public const string DefaultFaceCode = "face-smile";
    public const string DefaultOutfitCode = "outfit-explorer";
    public const string DefaultBodyColor = "#6C4DF6";
    public const string DefaultOutfitColor = "#C8F169";

    public static readonly IReadOnlyList<AvatarMaterial> Materials =
        [AvatarMaterial.Matte, AvatarMaterial.Glossy, AvatarMaterial.Metallic];

    public static readonly IReadOnlyList<AvatarAnimation> Animations =
        [AvatarAnimation.Idle, AvatarAnimation.Wave, AvatarAnimation.Bounce];
}
