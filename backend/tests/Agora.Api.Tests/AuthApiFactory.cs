using Agora.Modules.Ai.Infrastructure.Persistence;
using Agora.Modules.Avatar.Infrastructure.Persistence;
using Agora.Modules.Identity.Infrastructure.Persistence;
using Agora.Modules.Knowledge.Infrastructure.Persistence;
using Agora.Modules.Profiles.Infrastructure.Persistence;
using Agora.Modules.Social.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Agora.Api.Tests;

public sealed class AuthApiFactory : WebApplicationFactory<Program>
{
    private readonly string _identityDatabaseName = $"agora-identity-{Guid.NewGuid()}";
    private readonly string _profilesDatabaseName = $"agora-profiles-{Guid.NewGuid()}";
    private readonly string _avatarDatabaseName = $"agora-avatar-{Guid.NewGuid()}";
    private readonly string _knowledgeDatabaseName = $"agora-knowledge-{Guid.NewGuid()}";
    private readonly string _aiDatabaseName = $"agora-ai-{Guid.NewGuid()}";
    private readonly string _socialDatabaseName = $"agora-social-{Guid.NewGuid()}";
    private readonly int _authPermitLimit;

    public AuthApiFactory(int authPermitLimit = 1000)
    {
        _authPermitLimit = authPermitLimit;
        StoragePath = Path.Combine(
            Path.GetTempPath(),
            "agora-knowledge-tests",
            Guid.NewGuid().ToString("N"));
    }

    public string StoragePath { get; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting(
            "ConnectionStrings:Default",
            "Host=localhost;Port=5432;Database=agora_tests;Username=agora;Password=agora_local_dev");
        builder.UseSetting("Database:InitializeOnStartup", "true");
        builder.UseSetting("RateLimiting:AuthPermitLimit", _authPermitLimit.ToString());
        builder.UseSetting("Knowledge:ProcessingEnabled", "false");
        builder.UseSetting("Knowledge:StoragePath", StoragePath);

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IdentityDbContext>();
            services.RemoveAll<DbContextOptions<IdentityDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<IdentityDbContext>>();
            services.AddDbContext<IdentityDbContext>(options =>
                options.UseInMemoryDatabase(_identityDatabaseName));

            services.RemoveAll<ProfilesDbContext>();
            services.RemoveAll<DbContextOptions<ProfilesDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ProfilesDbContext>>();
            services.AddDbContext<ProfilesDbContext>(options =>
                options.UseInMemoryDatabase(_profilesDatabaseName));

            services.RemoveAll<AvatarDbContext>();
            services.RemoveAll<DbContextOptions<AvatarDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AvatarDbContext>>();
            services.AddDbContext<AvatarDbContext>(options =>
                options.UseInMemoryDatabase(_avatarDatabaseName));

            services.RemoveAll<KnowledgeDbContext>();
            services.RemoveAll<DbContextOptions<KnowledgeDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<KnowledgeDbContext>>();
            services.AddDbContext<KnowledgeDbContext>(options =>
                options.UseInMemoryDatabase(_knowledgeDatabaseName));

            services.RemoveAll<AiDbContext>();
            services.RemoveAll<DbContextOptions<AiDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AiDbContext>>();
            services.AddDbContext<AiDbContext>(options =>
                options.UseInMemoryDatabase(_aiDatabaseName));

            services.RemoveAll<SocialDbContext>();
            services.RemoveAll<DbContextOptions<SocialDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<SocialDbContext>>();
            services.AddDbContext<SocialDbContext>(options =>
                options.UseInMemoryDatabase(_socialDatabaseName));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try
        {
            if (Directory.Exists(StoragePath))
            {
                Directory.Delete(StoragePath, recursive: true);
            }
        }
        catch
        {
            // Limpieza best-effort del directorio temporal de pruebas.
        }
    }
}
