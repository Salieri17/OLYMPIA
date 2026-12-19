using Agora.Modules.Identity.Application.Abstractions;
using Agora.Modules.Profiles.Application.Abstractions;
using Agora.Modules.Profiles.Domain;

namespace Agora.Modules.Profiles.Infrastructure.Persistence;

internal sealed class ProfileGatewayAdapter(
    IProfileRepository profiles,
    TimeProvider timeProvider) : IProfileGateway
{
    public async Task EnsureProfileAsync(Guid userId, string displayName, CancellationToken cancellationToken)
    {
        var existing = await profiles.GetByUserIdAsync(userId, cancellationToken);
        if (existing is not null)
        {
            return;
        }

        var profile = new Profile(userId, displayName, null, timeProvider.GetUtcNow());
        await profiles.AddAsync(profile, cancellationToken);
        await profiles.SaveChangesAsync(cancellationToken);
    }

    public async Task<string?> GetDisplayNameAsync(Guid userId, CancellationToken cancellationToken)
    {
        var profile = await profiles.GetByUserIdAsync(userId, cancellationToken);
        return profile?.DisplayName;
    }

    public async Task<IReadOnlyDictionary<Guid, string>> GetDisplayNamesAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken)
    {
        var profilesFound = await profiles.GetByUserIdsAsync(userIds, cancellationToken);
        return profilesFound.ToDictionary(profile => profile.UserId, profile => profile.DisplayName);
    }

    public async Task<IReadOnlyList<ProfileSummary>> GetRecentProfilesAsync(
        int take,
        CancellationToken cancellationToken)
    {
        var recent = await profiles.GetRecentAsync(Math.Clamp(take, 1, 50), cancellationToken);
        return recent
            .Select(profile => new ProfileSummary(profile.UserId, profile.DisplayName, profile.Bio))
            .ToArray();
    }
}
