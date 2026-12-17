using Agora.Modules.Avatar.Application.Abstractions;
using Agora.Modules.Avatar.Application.Contracts;
using Agora.Modules.Avatar.Domain;

namespace Agora.Modules.Avatar.Application;

public sealed record AvatarUpdateResult(
    AvatarResponse? Avatar,
    IReadOnlyDictionary<string, string[]> Errors)
{
    public bool Succeeded => Avatar is not null;

    public static AvatarUpdateResult Success(AvatarResponse avatar) =>
        new(avatar, new Dictionary<string, string[]>());

    public static AvatarUpdateResult Invalid(IReadOnlyDictionary<string, string[]> errors) =>
        new(null, errors);
}

public sealed class AvatarService(IAvatarRepository repository, TimeProvider timeProvider)
{
    public async Task<AvatarCatalogResponse> GetCatalogAsync(CancellationToken cancellationToken)
    {
        var items = await repository.GetCatalogAsync(cancellationToken);
        var mapped = items
            .OrderBy(item => item.Slot)
            .ThenBy(item => item.Name, StringComparer.Ordinal)
            .Select(MapItem)
            .ToArray();

        return new AvatarCatalogResponse(
            mapped,
            AvatarOptions.Palette,
            AvatarOptions.Materials.Select(ToApiValue).ToArray(),
            AvatarOptions.Animations.Select(ToApiValue).ToArray());
    }

    public async Task<AvatarStateResponse> GetStateAsync(Guid userId, CancellationToken cancellationToken)
    {
        var avatar = await EnsureInitializedAsync(userId, cancellationToken);
        var inventory = await repository.GetInventoryAsync(userId, cancellationToken);

        return new AvatarStateResponse(
            MapAvatar(avatar),
            inventory.Select(item => item.ItemId).Distinct().Order().ToArray());
    }

    public async Task<AvatarUpdateResult> UpdateAsync(
        Guid userId,
        UpdateAvatarRequest request,
        CancellationToken cancellationToken)
    {
        var avatar = await EnsureInitializedAsync(userId, cancellationToken);
        var catalog = await repository.GetCatalogAsync(cancellationToken);
        var inventory = await repository.GetInventoryAsync(userId, cancellationToken);
        var itemsById = catalog.ToDictionary(item => item.Id);
        var ownedIds = inventory.Select(item => item.ItemId).ToHashSet();

        var errors = new Dictionary<string, string[]>();
        var bodyId = ValidateRequiredItem(request.BodyItemId, AvatarSlot.Body, "bodyItemId", itemsById, ownedIds, errors);
        var faceId = ValidateRequiredItem(request.FaceItemId, AvatarSlot.Face, "faceItemId", itemsById, ownedIds, errors);
        var outfitId = ValidateRequiredItem(request.OutfitItemId, AvatarSlot.Outfit, "outfitItemId", itemsById, ownedIds, errors);
        var hatId = ValidateOptionalItem(request.HatItemId, AvatarSlot.Hat, "hatItemId", itemsById, ownedIds, errors);
        var accessoryId = ValidateOptionalItem(request.AccessoryItemId, AvatarSlot.Accessory, "accessoryItemId", itemsById, ownedIds, errors);
        var backpackId = ValidateOptionalItem(request.BackpackItemId, AvatarSlot.Backpack, "backpackItemId", itemsById, ownedIds, errors);
        var effectId = ValidateOptionalItem(request.EffectItemId, AvatarSlot.Effect, "effectItemId", itemsById, ownedIds, errors);

        var bodyColor = NormalizeColor(request.BodyColor);
        if (bodyColor is null || !AvatarOptions.Palette.Contains(bodyColor, StringComparer.Ordinal))
        {
            errors["bodyColor"] = ["Selecciona un color de cuerpo de la paleta disponible."];
        }

        var outfitColor = NormalizeColor(request.OutfitColor);
        if (outfitColor is null || !AvatarOptions.Palette.Contains(outfitColor, StringComparer.Ordinal))
        {
            errors["outfitColor"] = ["Selecciona un color de traje de la paleta disponible."];
        }

        if (!TryParseOption<AvatarMaterial>(request.Material, out var material))
        {
            errors["material"] = ["El material seleccionado no es válido."];
        }

        if (!TryParseOption<AvatarAnimation>(request.Animation, out var animation))
        {
            errors["animation"] = ["La animación seleccionada no es válida."];
        }

        if (errors.Count > 0)
        {
            return AvatarUpdateResult.Invalid(errors);
        }

        avatar.UpdateAppearance(
            bodyId!.Value,
            faceId!.Value,
            outfitId!.Value,
            hatId,
            accessoryId,
            backpackId,
            effectId,
            bodyColor!,
            outfitColor!,
            material,
            animation,
            timeProvider.GetUtcNow());
        await repository.SaveChangesAsync(cancellationToken);

        return AvatarUpdateResult.Success(MapAvatar(avatar));
    }

    private async Task<UserAvatar> EnsureInitializedAsync(Guid userId, CancellationToken cancellationToken)
    {
        var avatar = await repository.GetAvatarAsync(userId, cancellationToken);
        var inventory = await repository.GetInventoryAsync(userId, cancellationToken);
        if (avatar is not null && inventory.Count > 0)
        {
            return avatar;
        }

        var catalog = await repository.GetCatalogAsync(cancellationToken);
        var now = timeProvider.GetUtcNow();
        var changed = false;

        if (inventory.Count == 0)
        {
            var starterItems = catalog
                .Where(item => item.IsStarter)
                .Select(item => new InventoryItem(userId, item.Id, now))
                .ToArray();
            if (starterItems.Length > 0)
            {
                await repository.AddInventoryItemsAsync(starterItems, cancellationToken);
                changed = true;
            }
        }

        if (avatar is null)
        {
            var body = FindDefault(catalog, AvatarOptions.DefaultBodyCode, AvatarSlot.Body);
            var face = FindDefault(catalog, AvatarOptions.DefaultFaceCode, AvatarSlot.Face);
            var outfit = FindDefault(catalog, AvatarOptions.DefaultOutfitCode, AvatarSlot.Outfit);
            avatar = new UserAvatar(userId, body.Id, face.Id, outfit.Id, now);
            await repository.AddAvatarAsync(avatar, cancellationToken);
            changed = true;
        }

        if (changed)
        {
            await repository.SaveChangesAsync(cancellationToken);
        }

        return avatar;
    }

    private static AvatarItem FindDefault(
        IReadOnlyList<AvatarItem> catalog,
        string preferredCode,
        AvatarSlot slot) =>
        catalog.FirstOrDefault(item => item.Code == preferredCode)
        ?? catalog.FirstOrDefault(item => item.Slot == slot)
        ?? throw new InvalidOperationException($"El catálogo de avatar no contiene elementos para el slot {slot}.");

    private static Guid? ValidateRequiredItem(
        Guid? itemId,
        AvatarSlot expectedSlot,
        string field,
        IReadOnlyDictionary<Guid, AvatarItem> catalog,
        IReadOnlySet<Guid> ownedIds,
        Dictionary<string, string[]> errors)
    {
        if (itemId is null)
        {
            errors[field] = ["Debes seleccionar un elemento para este espacio."];
            return null;
        }

        var valid = ValidateItem(itemId.Value, expectedSlot, field, catalog, ownedIds, errors);
        return valid ? itemId : null;
    }

    private static Guid? ValidateOptionalItem(
        Guid? itemId,
        AvatarSlot expectedSlot,
        string field,
        IReadOnlyDictionary<Guid, AvatarItem> catalog,
        IReadOnlySet<Guid> ownedIds,
        Dictionary<string, string[]> errors)
    {
        if (itemId is null)
        {
            return null;
        }

        return ValidateItem(itemId.Value, expectedSlot, field, catalog, ownedIds, errors) ? itemId : null;
    }

    private static bool ValidateItem(
        Guid itemId,
        AvatarSlot expectedSlot,
        string field,
        IReadOnlyDictionary<Guid, AvatarItem> catalog,
        IReadOnlySet<Guid> ownedIds,
        Dictionary<string, string[]> errors)
    {
        if (!catalog.TryGetValue(itemId, out var item))
        {
            errors[field] = ["El elemento seleccionado no existe en el catálogo."];
            return false;
        }

        if (item.Slot != expectedSlot)
        {
            errors[field] = ["El elemento seleccionado no corresponde a este espacio del avatar."];
            return false;
        }

        if (!ownedIds.Contains(itemId))
        {
            errors[field] = ["El elemento seleccionado no está desbloqueado en tu inventario."];
            return false;
        }

        return true;
    }

    private static string? NormalizeColor(string? color) =>
        string.IsNullOrWhiteSpace(color) ? null : color.Trim().ToUpperInvariant();

    private static bool TryParseOption<TEnum>(string? value, out TEnum parsed)
        where TEnum : struct, Enum
    {
        if (Enum.TryParse<TEnum>(value?.Trim(), ignoreCase: true, out parsed) && Enum.IsDefined(parsed))
        {
            return true;
        }

        parsed = default;
        return false;
    }

    private static string ToApiValue<TEnum>(TEnum value)
        where TEnum : struct, Enum =>
        value.ToString().ToLowerInvariant();

    private static AvatarItemResponse MapItem(AvatarItem item) =>
        new(
            item.Id,
            item.Code,
            item.Name,
            item.Description,
            ToApiValue(item.Slot),
            item.IsStarter);

    private static AvatarResponse MapAvatar(UserAvatar avatar) =>
        new(
            avatar.UserId,
            avatar.BodyItemId,
            avatar.FaceItemId,
            avatar.OutfitItemId,
            avatar.HatItemId,
            avatar.AccessoryItemId,
            avatar.BackpackItemId,
            avatar.EffectItemId,
            avatar.BodyColor,
            avatar.OutfitColor,
            ToApiValue(avatar.Material),
            ToApiValue(avatar.Animation),
            avatar.UpdatedAt);
}
