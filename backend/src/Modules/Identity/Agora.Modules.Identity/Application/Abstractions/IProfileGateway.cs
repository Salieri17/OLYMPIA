namespace Agora.Modules.Identity.Application.Abstractions;

public sealed record ProfileSummary(Guid UserId, string DisplayName, string? Bio);

/// <summary>
/// Contrato de aplicación que Identity (y otros módulos que lo necesiten)
/// usa para aprovisionar y consultar perfiles sin acceder a las tablas de Profiles.
/// </summary>
public interface IProfileGateway
{
    Task EnsureProfileAsync(Guid userId, string displayName, CancellationToken cancellationToken);

    Task<string?> GetDisplayNameAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, string>> GetDisplayNamesAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ProfileSummary>> GetRecentProfilesAsync(
        int take,
        CancellationToken cancellationToken);
}
