using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Agora.Modules.Social.Application.World;

public sealed class SocialWorldFeedWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<SocialWorldFeedOptions> options,
    ILogger<SocialWorldFeedWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        var initialDelay = TimeSpan.FromSeconds(Math.Max(0, settings.InitialDelaySeconds));
        if (initialDelay > TimeSpan.Zero)
        {
            try
            {
                await Task.Delay(initialDelay, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }

        var checkInterval = TimeSpan.FromMinutes(Math.Clamp(settings.CheckIntervalMinutes, 1, 60));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var service = scope.ServiceProvider.GetService<SocialWorldFeedService>();
                if (service is not null)
                {
                    await service.GenerateIfDueAsync(stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Fallo en el ciclo periódico del mundo IA.");
            }

            try
            {
                await Task.Delay(checkInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }
}
