namespace Agora.Modules.Avatar.Application.Contracts;

public sealed record AvatarItemResponse(
    Guid Id,
    string Code,
    string Name,
    string Description,
    string Slot,
    bool IsStarter);

public sealed record AvatarCatalogResponse(
    IReadOnlyList<AvatarItemResponse> Items,
    IReadOnlyList<string> Palette,
    IReadOnlyList<string> Materials,
    IReadOnlyList<string> Animations);

public sealed record AvatarResponse(
    Guid UserId,
    Guid BodyItemId,
    Guid FaceItemId,
    Guid OutfitItemId,
    Guid? HatItemId,
    Guid? AccessoryItemId,
    Guid? BackpackItemId,
    Guid? EffectItemId,
    string BodyColor,
    string OutfitColor,
    string Material,
    string Animation,
    DateTimeOffset UpdatedAt);

public sealed record AvatarStateResponse(
    AvatarResponse Avatar,
    IReadOnlyList<Guid> InventoryItemIds);

public sealed record UpdateAvatarRequest(
    Guid? BodyItemId,
    Guid? FaceItemId,
    Guid? OutfitItemId,
    Guid? HatItemId,
    Guid? AccessoryItemId,
    Guid? BackpackItemId,
    Guid? EffectItemId,
    string? BodyColor,
    string? OutfitColor,
    string? Material,
    string? Animation);
