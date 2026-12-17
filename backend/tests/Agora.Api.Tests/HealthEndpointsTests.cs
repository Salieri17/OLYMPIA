using System.Net;
using System.Net.Http.Json;
using Agora.Api.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace Agora.Api.Tests;

public sealed class HealthApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Database:InitializeOnStartup", "false");
    }
}

public sealed class HealthEndpointsTests : IClassFixture<HealthApiFactory>
{
    private readonly HealthApiFactory _factory;

    public HealthEndpointsTests(HealthApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetLiveness_ReturnsHealthyResponse()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.NotNull(payload);
        Assert.Equal("healthy", payload.Status);
        Assert.Equal("healthy", payload.Checks["self"]);
        Assert.Equal(TimeSpan.Zero, payload.Timestamp.Offset);
    }

    [Fact]
    public async Task GetReadiness_WhenDatabaseIsHealthy_ReturnsOk()
    {
        using var factory = WithReadiness(new StubHealthCheck(HealthStatus.Healthy));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/health/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.NotNull(payload);
        Assert.Equal("healthy", payload.Status);
        Assert.Equal("healthy", payload.Checks["postgres"]);
    }

    [Fact]
    public async Task GetReadiness_WhenDatabaseIsUnhealthy_ReturnsServiceUnavailable()
    {
        using var factory = WithReadiness(new StubHealthCheck(HealthStatus.Unhealthy));
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/health/ready");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.NotNull(payload);
        Assert.Equal("unhealthy", payload.Status);
        Assert.Equal("unhealthy", payload.Checks["postgres"]);
    }

    private WebApplicationFactory<Program> WithReadiness(IHealthCheck healthCheck) =>
        _factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("Database:InitializeOnStartup", "false");
            builder.ConfigureServices(services =>
            {
                services.Configure<HealthCheckServiceOptions>(options =>
                {
                    options.Registrations.Clear();
                    options.Registrations.Add(new HealthCheckRegistration(
                        "postgres",
                        _ => healthCheck,
                        failureStatus: null,
                        tags: ["ready"]));
                });
            });
        });

    private sealed class StubHealthCheck(HealthStatus status) : IHealthCheck
    {
        public Task<HealthCheckResult> CheckHealthAsync(
            HealthCheckContext context,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new HealthCheckResult(status));
    }
}
