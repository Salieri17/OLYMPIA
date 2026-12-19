using Agora.Modules.Ai.Application.Abstractions;
using Agora.Modules.Ai.Application.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Agora.Modules.Ai.Application.Llm;

/// <summary>
/// Envuelve un proveedor LLM real con validaciones de tamaño de entrada, límite de
/// solicitudes por minuto, presupuesto diario estimado y coalescencia de peticiones
/// idénticas concurrentes. Los costos reales se registran además en ai_usage_logs
/// por los servicios de aplicación a partir de LlmResponse.EstimatedCostUsd.
/// </summary>
public sealed class GuardedLlmProvider(
    ILLMProvider inner,
    IOptions<AiOptions> options,
    IAiRepository repository,
    TimeProvider timeProvider,
    LlmRateLimiter rateLimiter,
    LlmDuplicateRequestGuard duplicateGuard,
    ILogger<GuardedLlmProvider> logger) : ILLMProvider
{
    private readonly AiOptions _options = options.Value;

    public string ProviderId => inner.ProviderId;

    public bool SupportsEmbeddings => inner.SupportsEmbeddings;

    public Task<LlmResponse> GenerateResponseAsync(
        LlmRequest request,
        CancellationToken cancellationToken) =>
        ExecuteAsync(request, structured: false, cancellationToken);

    public Task<LlmResponse> GenerateStructuredResponseAsync(
        LlmRequest request,
        CancellationToken cancellationToken) =>
        ExecuteAsync(request, structured: true, cancellationToken);

    public async Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken cancellationToken)
    {
        if (!inner.SupportsEmbeddings)
        {
            throw new NotSupportedException("El proveedor de IA configurado no soporta embeddings.");
        }

        if (text.Length > Math.Max(1, _options.MaxInputCharacters))
        {
            throw new LlmProviderException("El texto para embeddings supera el máximo configurado.", false);
        }

        EnsureRateLimit();
        return await inner.GenerateEmbeddingAsync(text, cancellationToken);
    }

    private async Task<LlmResponse> ExecuteAsync(
        LlmRequest request,
        bool structured,
        CancellationToken cancellationToken)
    {
        if (request.Messages.Count == 0)
        {
            throw new LlmProviderException("La solicitud al proveedor de IA no contiene mensajes.", false);
        }

        var totalCharacters = request.Messages.Sum(message => message.Content.Length);
        if (totalCharacters > Math.Max(1, _options.MaxInputCharacters))
        {
            throw new LlmProviderException(
                $"La solicitud supera el máximo de {_options.MaxInputCharacters} caracteres de entrada configurado.",
                false);
        }

        EnsureRateLimit();
        var taskOptions = _options.ResolveTask(request.Task, request.Temperature, request.MaxOutputTokens);
        await EnsureBudgetAsync(totalCharacters, taskOptions.MaxOutputTokens, cancellationToken);

        var effectiveRequest = request with { Temperature = taskOptions.Temperature, MaxOutputTokens = taskOptions.MaxOutputTokens };
        var key = LlmDuplicateRequestGuard.BuildKey(inner.ProviderId, effectiveRequest);
        logger.LogDebug("Llamada LLM task={Task} provider={Provider} chars={Chars}", request.Task, inner.ProviderId, totalCharacters);
        return await duplicateGuard.CoalesceAsync(
            key,
            token => structured
                ? inner.GenerateStructuredResponseAsync(effectiveRequest, token)
                : inner.GenerateResponseAsync(effectiveRequest, token),
            cancellationToken);
    }

    private void EnsureRateLimit()
    {
        if (!rateLimiter.TryAcquire(_options.MaxRequestsPerMinute, out var retryAfter))
        {
            throw new LlmProviderException(
                $"Se alcanzó el límite de {_options.MaxRequestsPerMinute} solicitudes de IA por minuto. Reintenta en {Math.Ceiling(Math.Max(0, retryAfter.TotalSeconds))} segundos.",
                false);
        }
    }

    private async Task EnsureBudgetAsync(int inputCharacters, int maxOutputTokens, CancellationToken cancellationToken)
    {
        if (_options.MaxDailyBudgetUsd <= 0 ||
            (_options.Pricing.InputPerMillionUsd <= 0 && _options.Pricing.OutputPerMillionUsd <= 0))
        {
            return;
        }

        var now = timeProvider.GetUtcNow();
        var startOfDay = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero);
        var logs = await repository.GetUsageLogsSinceAsync(startOfDay, cancellationToken);
        var spentToday = logs.Sum(log => log.CostEstimateUsd);
        var estimatedInputTokens = (long)Math.Ceiling(inputCharacters / 4.0);
        var estimatedCost = _options.EstimateCost(estimatedInputTokens, maxOutputTokens);
        if (spentToday + estimatedCost > _options.MaxDailyBudgetUsd)
        {
            throw new LlmProviderException(
                $"Se alcanzó el presupuesto diario de IA configurado (${_options.MaxDailyBudgetUsd:0.####}).",
                false);
        }
    }
}
