using Agora.Modules.Profiles.Application.Abstractions;
using Agora.Modules.Profiles.Domain;
using Microsoft.EntityFrameworkCore;

namespace Agora.Modules.Profiles.Infrastructure.Persistence;

internal sealed class ProfileRepository(ProfilesDbContext dbContext) : IProfileRepository
{
    public Task<Profile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken) =>
        dbContext.Profiles.SingleOrDefaultAsync(profile => profile.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<Profile>> GetByUserIdsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken)
    {
        if (userIds.Count == 0)
        {
            return [];
        }

        return await dbContext.Profiles
            .AsNoTracking()
            .Where(profile => userIds.Contains(profile.UserId))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Profile>> GetRecentAsync(int take, CancellationToken cancellationToken) =>
        await dbContext.Profiles
            .AsNoTracking()
            .OrderByDescending(profile => profile.CreatedAt)
            .Take(take)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Profile profile, CancellationToken cancellationToken) =>
        await dbContext.Profiles.AddAsync(profile, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => dbContext.SaveChangesAsync(cancellationToken);
}
