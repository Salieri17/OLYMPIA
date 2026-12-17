using Agora.Modules.Identity.Application.Abstractions;
using Agora.Modules.Identity.Domain;
using Microsoft.EntityFrameworkCore;

namespace Agora.Modules.Identity.Infrastructure.Persistence;

internal sealed class RoleRepository(IdentityDbContext dbContext) : IRoleRepository
{
    public Task<Role?> GetByNameAsync(string name, CancellationToken cancellationToken) =>
        dbContext.Roles
            .Include(role => role.RolePermissions)
            .SingleOrDefaultAsync(role => role.Name == name, cancellationToken);

    public async Task<IReadOnlyList<Role>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken) =>
        await dbContext.Roles
            .AsNoTracking()
            .Include(role => role.RolePermissions)
            .Where(role => ids.Contains(role.Id))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Role>> GetAllAsync(CancellationToken cancellationToken) =>
        await dbContext.Roles
            .AsNoTracking()
            .Include(role => role.RolePermissions)
            .ToListAsync(cancellationToken);
}
