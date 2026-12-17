namespace Agora.Modules.Avatar.Domain;

public sealed class UserAvatar
{
    public Guid UserId { get; private set; }

    public Guid BodyItemId { get; private set; }

    public Guid FaceItemId { get; private set; }

    public Guid OutfitItemId { get; private set; }

    public Guid? HatItemId { get; private set; }

    public Guid? AccessoryItemId { get; private set; }

    public Guid? BackpackItemId { get; private set; }

    public Guid? EffectItemId { get; private set; }

    public string BodyColor { get; private set; } = AvatarOptions.DefaultBodyColor;

    public string OutfitColor { get; private set; } = AvatarOptions.DefaultOutfitColor;

    public AvatarMaterial Material { get; private set; }

    public AvatarAnimation Animation { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private UserAvatar()
    {
    }

    public UserAvatar(
        Guid userId,
        Guid bodyItemId,
        Guid faceItemId,
        Guid outfitItemId,
        DateTimeOffset createdAt)
    {
        UserId = userId;
        BodyItemId = bodyItemId;
        FaceItemId = faceItemId;
        OutfitItemId = outfitItemId;
        BodyColor = AvatarOptions.DefaultBodyColor;
        OutfitColor = AvatarOptions.DefaultOutfitColor;
        Material = AvatarMaterial.Matte;
        Animation = AvatarAnimation.Idle;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public void UpdateAppearance(
        Guid bodyItemId,
        Guid faceItemId,
        Guid outfitItemId,
        Guid? hatItemId,
        Guid? accessoryItemId,
        Guid? backpackItemId,
        Guid? effectItemId,
        string bodyColor,
        string outfitColor,
        AvatarMaterial material,
        AvatarAnimation animation,
        DateTimeOffset updatedAt)
    {
        BodyItemId = bodyItemId;
        FaceItemId = faceItemId;
        OutfitItemId = outfitItemId;
        HatItemId = hatItemId;
        AccessoryItemId = accessoryItemId;
        BackpackItemId = backpackItemId;
        EffectItemId = effectItemId;
        BodyColor = bodyColor;
        OutfitColor = outfitColor;
        Material = material;
        Animation = animation;
        UpdatedAt = updatedAt;
    }
}
