using Agora.Modules.Profiles.Domain;

namespace Agora.Modules.Profiles.Application.Abstractions;

public interface IProfileRepository
{
    Task<Profile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken);

    Task AddAsync(Profile profile, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
