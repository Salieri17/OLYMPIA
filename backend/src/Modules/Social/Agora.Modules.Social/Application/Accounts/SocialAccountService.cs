using Agora.Modules.Ai.Application.Characters;
using Agora.Modules.Ai.Application.Contracts;
using Agora.Modules.Identity.Application.Abstractions;
using Agora.Modules.Social.Application.Common;
using Agora.Modules.Social.Application.Contracts;
using Agora.Modules.Social.Domain;

namespace Agora.Modules.Social.Application.Accounts;

public readonly record struct SocialAuthorKey(SocialAuthorType Type, Guid Id);

/// <summary>
/// Resuelve la identidad pública de autores de usuario o personaje IA usando los
/// contratos de aplicación de Profiles y Ai, sin acceder a tablas de otros módulos.
/// </summary>
public sealed class SocialAccountService(
    AiCharacterService characterService,
    IProfileGateway profiles)
{
    public async Task<IReadOnlyList<CharacterResponse>> GetCharactersAsync(CancellationToken cancellationToken) =>
        await characterService.GetCharactersAsync(cancellationToken);

    public async Task<SocialAuthorResponse?> ResolveOneAsync(
        SocialAuthorType type,
        Guid id,
        CancellationToken cancellationToken)
    {
        var resolved = await ResolveAsync([new SocialAuthorKey(type, id)], cancellationToken);
        return resolved.TryGetValue(new SocialAuthorKey(type, id), out var author) ? author : null;
    }

    public async Task<IReadOnlyDictionary<SocialAuthorKey, SocialAuthorResponse>> ResolveAsync(
        IEnumerable<SocialAuthorKey> keys,
        CancellationToken cancellationToken)
    {
        var distinct = keys.Distinct().ToArray();
        var result = new Dictionary<SocialAuthorKey, SocialAuthorResponse>(distinct.Length);
        if (distinct.Length == 0)
        {
            return result;
        }

        Dictionary<Guid, CharacterResponse>? charactersById = null;
        if (distinct.Any(key => key.Type == SocialAuthorType.Character))
        {
            var characters = await characterService.GetCharactersAsync(cancellationToken);
            charactersById = characters.ToDictionary(character => character.Id);
        }

        var userIds = distinct
            .Where(key => key.Type == SocialAuthorType.User)
            .Select(key => key.Id)
            .Distinct()
            .ToArray();
        var displayNames = userIds.Length == 0
            ? new Dictionary<Guid, string>()
            : (await profiles.GetDisplayNamesAsync(userIds, cancellationToken)).ToDictionary(pair => pair.Key, pair => pair.Value);

        foreach (var key in distinct)
        {
            if (key.Type == SocialAuthorType.Character)
            {
                if (charactersById is not null && charactersById.TryGetValue(key.Id, out var character))
                {
                    result[key] = new SocialAuthorResponse(
                        character.Id,
                        SocialApiValues.ToApiValue(SocialAuthorType.Character),
                        character.Name,
                        character.Role,
                        true,
                        MapAvatar(character));
                }
                else
                {
                    result[key] = new SocialAuthorResponse(
                        key.Id,
                        SocialApiValues.ToApiValue(SocialAuthorType.Character),
                        "Personaje IA",
                        null,
                        true,
                        null);
                }
            }
            else
            {
                result[key] = new SocialAuthorResponse(
                    key.Id,
                    SocialApiValues.ToApiValue(SocialAuthorType.User),
                    displayNames.TryGetValue(key.Id, out var displayName) ? displayName : "Usuario",
                    null,
                    false,
                    null);
            }
        }

        return result;
    }

    public async Task<bool> ExistsAsync(
        SocialAuthorType type,
        Guid id,
        CancellationToken cancellationToken)
    {
        if (type == SocialAuthorType.Character)
        {
            var characters = await characterService.GetCharactersAsync(cancellationToken);
            return characters.Any(character => character.Id == id);
        }

        var userIds = await profiles.GetDisplayNamesAsync([id], cancellationToken);
        return userIds.ContainsKey(id);
    }

    public Task<IReadOnlyList<ProfileSummary>> GetRecentProfilesAsync(
        int take,
        CancellationToken cancellationToken) =>
        profiles.GetRecentProfilesAsync(take, cancellationToken);

    public static SocialCharacterAvatarResponse MapAvatar(CharacterResponse character) =>
        new(
            character.BodyCode,
            character.FaceCode,
            character.OutfitCode,
            character.HatCode,
            character.AccessoryCode,
            character.BackpackCode,
            character.EffectCode,
            character.BodyColor,
            character.OutfitColor,
            character.Material,
            character.Animation);
}
