using System.Text.Json;
using Agora.Api.Contracts;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Agora.Api.Infrastructure.Health;

internal static class HealthResponseWriter
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public static Task WriteAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json; charset=utf-8";
        context.Response.Headers.CacheControl = "no-store";

        var response = new HealthResponse(
            report.Status.ToString().ToLowerInvariant(),
            report.Entries.ToDictionary(
                entry => entry.Key,
                entry => entry.Value.Status.ToString().ToLowerInvariant()),
            DateTimeOffset.UtcNow);

        return context.Response.WriteAsJsonAsync(response, SerializerOptions);
    }
}
