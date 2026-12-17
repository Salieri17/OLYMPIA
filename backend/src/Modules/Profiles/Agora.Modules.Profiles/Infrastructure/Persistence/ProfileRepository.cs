using Agora.Modules.Profiles.Application.Abstractions;
using Agora.Modules.Profiles.Domain;
using Microsoft.EntityFrameworkCore;

namespace Agora.Modules.Profiles.Infrastructure.Persistence;

internal sealed class ProfileRepository(ProfilesDbContext dbContext) : IProfileRepository
{
    public Task<Profile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken) =>
        dbContext.Profiles.SingleOrDefaultAsync(profile => profile.UserId == userId, cancellationToken);

    public async Task AddAsync(Profile profile, CancellationToken cancellationToken) =>
        await dbContext.Profiles.AddAsync(profile, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
