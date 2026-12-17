using Agora.Modules.Knowledge.Application;
using Agora.Modules.Knowledge.Application.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Agora.Modules.Knowledge.Infrastructure.Processing;

public sealed class KnowledgeProcessingWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<KnowledgeProcessingWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var pollIntervalMs = Math.Max(250, configuration.GetValue("Knowledge:ProcessingPollIntervalMs", 1500));
        var lastRecovery = DateTimeOffset.MinValue;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var repository = scope.ServiceProvider.GetRequiredService<IKnowledgeRepository>();
                if (DateTimeOffset.UtcNow - lastRecovery > TimeSpan.FromMinutes(1))
                {
                    await repository.RecoverStaleProcessingAsync(TimeSpan.FromMinutes(5), stoppingToken);
                    lastRecovery = DateTimeOffset.UtcNow;
                }

                var documentId = await repository.GetNextPendingDocumentIdAsync(stoppingToken);
                if (documentId is not null)
                {
                    var processor = scope.ServiceProvider.GetRequiredService<DocumentProcessor>();
                    await processor.ProcessAsync(documentId.Value, stoppingToken);
                    continue;
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Error en el worker de procesamiento de conocimiento.");
            }

            try
            {
                await Task.Delay(pollIntervalMs, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}
