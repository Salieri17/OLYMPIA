using Agora.Api.Endpoints;
using Agora.Api.Infrastructure.Health;
using Agora.Api.Infrastructure.Persistence;
using Agora.Modules.Ai.Api;
using Agora.Modules.Ai.Infrastructure.Persistence;
using Agora.Modules.Avatar.Api;
using Agora.Modules.Avatar.Infrastructure.Persistence;
using Agora.Modules.Identity.Api;
using Agora.Modules.Identity.Infrastructure.Persistence;
using Agora.Modules.Knowledge.Api;
using Agora.Modules.Knowledge.Application;
using Agora.Modules.Knowledge.Infrastructure.Persistence;
using Agora.Modules.Profiles.Api;
using Agora.Modules.Profiles.Infrastructure.Persistence;
using Agora.Modules.Social.Api;
using Agora.Modules.Social.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "La cadena de conexión 'ConnectionStrings:Default' es obligatoria. " +
        "Configúrala mediante variables de entorno o user-secrets.");
}

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddDbContext<AgoraDbContext>(options => options.UseNpgsql(connectionString));

builder.Services.AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy(), tags: ["live"])
    .AddCheck<PostgresHealthCheck>("postgres", tags: ["ready"]);

builder.Services.AddIdentityModule(builder.Configuration);
builder.Services.AddProfilesModule(builder.Configuration);
builder.Services.AddAvatarModule(builder.Configuration);
builder.Services.AddKnowledgeModule(builder.Configuration);
builder.Services.AddAiModule(builder.Configuration);
builder.Services.AddSocialModule(builder.Configuration);

var maxKnowledgeFileSize = builder.Configuration.GetValue<long?>("Knowledge:MaxFileSizeBytes")
    ?? KnowledgeLimits.DefaultMaxFileSizeBytes;
var maxKnowledgeRequestSize = maxKnowledgeFileSize + (1024 * 1024);
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = maxKnowledgeRequestSize);
builder.Services.Configure<FormOptions>(options => options.MultipartBodyLengthLimit = maxKnowledgeRequestSize);

var app = builder.Build();

app.UseExceptionHandler();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapHealthEndpoints();
app.MapIdentityEndpoints();
app.MapProfileEndpoints();
app.MapAvatarEndpoints();
app.MapKnowledgeEndpoints();
app.MapAiEndpoints();
app.MapSocialEndpoints();

if (app.Configuration.GetValue("Database:InitializeOnStartup", false))
{
    try
    {
        await IdentityDatabaseInitializer.InitializeAsync(app.Services);
        await ProfilesDatabaseInitializer.InitializeAsync(app.Services);
        await AvatarDatabaseInitializer.InitializeAsync(app.Services);
        await KnowledgeDatabaseInitializer.InitializeAsync(app.Services);
        await AiDatabaseInitializer.InitializeAsync(app.Services);
        await SocialDatabaseInitializer.InitializeAsync(app.Services);
    }
    catch (Exception exception)
    {
        app.Logger.LogError(
            exception,
            "No se pudo inicializar la base de datos al arrancar. La API seguirá respondiendo y la readiness reflejará el estado real.");
    }
}

app.Run();

public partial class Program;
