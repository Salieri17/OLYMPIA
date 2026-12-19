using Agora.Modules.Ai.Application.Abstractions;

namespace Agora.Modules.Ai.Application.Configuration;

public sealed class AiOptions
{
    public string Provider { get; set; } = "local";

    public int TimeoutSeconds { get; set; } = 60;

    public int MaxRetries { get; set; } = 2;

    public int RetryBaseDelayMs { get; set; } = 400;

    public int MaxRequestsPerMinute { get; set; } = 30;

    public int MaxInputCharacters { get; set; } = 24000;

    public decimal MaxDailyBudgetUsd { get; set; } = 2m;

    public string? DefaultModel { get; set; }

    public double? DefaultTemperature { get; set; } = 0.8;

    public int DefaultMaxOutputTokens { get; set; } = 900;

    public Dictionary<string, AiTaskOptions> Tasks { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public AiProviderEndpointOptions OpenAiCompatible { get; set; } = new();

    public AiProviderEndpointOptions DeepSeek { get; set; } = new();

    public AiPricingOptions Pricing { get; set; } = new();

    public ResolvedAiTaskOptions ResolveTask(
        LlmTaskKind task,
        double? temperatureOverride = null,
        int? maxOutputTokensOverride = null)
    {
        AiTaskOptions? taskOptions = null;
        var key = task.ToString();
        if (Tasks.Count > 0)
        {
            if (!Tasks.TryGetValue(key, out taskOptions))
            {
                taskOptions = Tasks
                    .FirstOrDefault(pair => string.Equals(pair.Key, key, StringComparison.OrdinalIgnoreCase))
                    .Value;
            }
        }

        var endpoint = ResolveEndpoint();
        var model = taskOptions?.Model;
        if (string.IsNullOrWhiteSpace(model))
        {
            model = DefaultModel;
        }

        if (string.IsNullOrWhiteSpace(model))
        {
            model = endpoint.Model;
        }

        if (string.IsNullOrWhiteSpace(model))
        {
            throw new LlmProviderException(
                $"No hay modelo configurado para la tarea '{key}'. Configura Ai:Tasks:{key}:Model, Ai:DefaultModel o Ai:{EndpointSectionName}:Model.",
                false);
        }

        return new ResolvedAiTaskOptions(
            model.Trim(),
            temperatureOverride ?? taskOptions?.Temperature ?? DefaultTemperature ?? 0.8,
            Math.Clamp(maxOutputTokensOverride ?? taskOptions?.MaxOutputTokens ?? DefaultMaxOutputTokens, 1, 8192));
    }

    public AiProviderEndpointOptions ResolveEndpoint()
    {
        var provider = (Provider ?? "local").Trim().ToLowerInvariant();
        return provider == "deepseek" ? DeepSeek : OpenAiCompatible;
    }

    public string EndpointSectionName =>
        (Provider ?? "local").Trim().Equals("deepseek", StringComparison.OrdinalIgnoreCase)
            ? "DeepSeek"
            : "OpenAiCompatible";

    public string? ResolveEmbeddingModel()
    {
        var endpoint = ResolveEndpoint();
        return string.IsNullOrWhiteSpace(endpoint.EmbeddingModel) ? null : endpoint.EmbeddingModel.Trim();
    }

    public decimal EstimateCost(long inputTokens, long outputTokens) =>
        ((inputTokens / 1_000_000m) * Pricing.InputPerMillionUsd) +
        ((outputTokens / 1_000_000m) * Pricing.OutputPerMillionUsd);
}

public sealed class AiTaskOptions
{
    public string? Model { get; set; }

    public double? Temperature { get; set; }

    public int? MaxOutputTokens { get; set; }
}

public sealed class AiProviderEndpointOptions
{
    public string? BaseUrl { get; set; }

    public string? ApiKey { get; set; }

    public string? Model { get; set; }

    public string? EmbeddingModel { get; set; }
}

public sealed class AiPricingOptions
{
    public decimal InputPerMillionUsd { get; set; }

    public decimal OutputPerMillionUsd { get; set; }
}

public sealed record ResolvedAiTaskOptions(
    string Model,
    double Temperature,
    int MaxOutputTokens);
