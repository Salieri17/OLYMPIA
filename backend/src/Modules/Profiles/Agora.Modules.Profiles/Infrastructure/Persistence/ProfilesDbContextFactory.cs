using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Agora.Modules.Profiles.Infrastructure.Persistence;

public sealed class ProfilesDbContextFactory : IDesignTimeDbContextFactory<ProfilesDbContext>
{
    public ProfilesDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ProfilesDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=agora;Username=agora;Password=agora_local_dev")
            .Options;

        return new ProfilesDbContext(options);
    }
}
