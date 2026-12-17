using Agora.Modules.Identity.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Agora.Modules.Identity.Infrastructure.Persistence;

public static class IdentityDatabaseInitializer
{
    private static readonly Guid MemberRoleId = Guid.Parse("6f3f1d4e-1b2a-4c3d-9e8f-0a1b2c3d4e01");
    private static readonly Guid AdminRoleId = Guid.Parse("6f3f1d4e-1b2a-4c3d-9e8f-0a1b2c3d4e02");

    public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();

        if (dbContext.Database.IsRelational())
        {
            await dbContext.Database.MigrateAsync(cancellationToken);
        }
        else
        {
            await dbContext.Database.EnsureCreatedAsync(cancellationToken);
        }

        await SeedRolesAsync(dbContext, cancellationToken);
    }

    private static async Task SeedRolesAsync(IdentityDbContext dbContext, CancellationToken cancellationToken)
    {
        var member = await dbContext.Roles
            .Include(role => role.RolePermissions)
            .SingleOrDefaultAsync(role => role.Name == Roles.Member, cancellationToken);
        if (member is null)
        {
            member = new Role(MemberRoleId, Roles.Member, "Cuenta estándar con acceso a su propio perfil.");
            dbContext.Roles.Add(member);
        }

        SyncPermissions(member, Permissions.Member);

        var admin = await dbContext.Roles
            .Include(role => role.RolePermissions)
            .SingleOrDefaultAsync(role => role.Name == Roles.Admin, cancellationToken);
        if (admin is null)
        {
            admin = new Role(AdminRoleId, Roles.Admin, "Administración básica de usuarios y permisos.");
            dbContext.Roles.Add(admin);
        }

        SyncPermissions(admin, Permissions.Admin);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static void SyncPermissions(Role role, IReadOnlyList<string> desiredPermissions)
    {
        foreach (var permission in desiredPermissions)
        {
            role.Grant(permission);
        }

        var obsoletePermissions = role.RolePermissions
            .Select(rolePermission => rolePermission.Permission)
            .Where(permission => !desiredPermissions.Contains(permission, StringComparer.Ordinal))
            .ToArray();
        foreach (var permission in obsoletePermissions)
        {
            role.Revoke(permission);
        }
    }
}
