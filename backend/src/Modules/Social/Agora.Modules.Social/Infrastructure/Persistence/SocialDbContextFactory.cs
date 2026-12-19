using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Agora.Modules.Social.Infrastructure.Persistence;

public sealed class SocialDbContextFactory : IDesignTimeDbContextFactory<SocialDbContext>
{
    public SocialDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<SocialDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=agora;Username=agora;Password=agora_local_dev")
            .Options;

        return new SocialDbContext(options);
    }
}
