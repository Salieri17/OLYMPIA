using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Agora.Modules.Avatar.Infrastructure.Persistence;

public sealed class AvatarDbContextFactory : IDesignTimeDbContextFactory<AvatarDbContext>
{
    public AvatarDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AvatarDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=agora;Username=agora;Password=agora_local_dev")
            .Options;

        return new AvatarDbContext(options);
    }
}
