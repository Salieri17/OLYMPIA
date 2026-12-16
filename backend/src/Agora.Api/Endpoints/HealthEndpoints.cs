using Agora.Api.Infrastructure.Health;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace Agora.Api.Endpoints;

public static class HealthEndpoints
{
    private const string LiveTag = "live";
    private const string ReadyTag = "ready";

    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHealthChecks("/api/health", new HealthCheckOptions
        {
            Predicate = registration => registration.Tags.Contains(LiveTag),
            ResponseWriter = HealthResponseWriter.WriteAsync,
        })
        .WithName("GetLiveness")
        .WithTags("Health")
        .WithSummary("Comprueba que el proceso de la API está vivo.");

        endpoints.MapHealthChecks("/api/health/ready", new HealthCheckOptions
        {
            Predicate = registration => registration.Tags.Contains(ReadyTag),
            ResponseWriter = HealthResponseWriter.WriteAsync,
        })
        .WithName("GetReadiness")
        .WithTags("Health")
        .WithSummary("Comprueba que la API puede alcanzar sus dependencias críticas.");

        return endpoints;
    }
}
