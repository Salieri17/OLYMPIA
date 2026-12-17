using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Pgvector.EntityFrameworkCore;

namespace Agora.Modules.Knowledge.Infrastructure.Persistence;

public sealed class KnowledgeDbContextFactory : IDesignTimeDbContextFactory<KnowledgeDbContext>
{
    public KnowledgeDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<KnowledgeDbContext>()
            .UseNpgsql(
                "Host=localhost;Port=5432;Database=agora;Username=agora;Password=agora_local_dev",
                npgsql => npgsql.UseVector())
            .Options;

        return new KnowledgeDbContext(options);
    }
}
