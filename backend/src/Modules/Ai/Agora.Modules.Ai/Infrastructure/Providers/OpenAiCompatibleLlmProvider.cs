using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Agora.Modules.Ai.Application.Abstractions;
using Agora.Modules.Ai.Application.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Agora.Modules.Ai.Infrastructure.Providers;

/// <summary>
/// Proveedor real para APIs compatibles con chat/completions (DeepSeek, OpenAI,
/// Ollama, LM Studio, vLLM...). Implementa el puerto ILLMProvider con timeout por
/// intento, reintentos controlados para errores transitorios, respuesta estructurada
/// JSON y embeddings cuando el endpoint configurado los soporta.
/// </summary>
public sealed class OpenAiCompatibleLlmProvider(
    HttpClient httpClient,
    IOptions<AiOptions> options,
    ILogger<OpenAiCompatibleLlmProvider> logger) : ILLMProvider
{
    private readonly AiOptions _options = options.Value;
    private readonly HttpClient _httpClient = httpClient;
    private readonly ILogger<OpenAiCompatibleLlmProvider> _logger = logger;

    public string ProviderId => (_options.Provider ?? "openai-compatible").Trim().ToLowerInvariant();

    public bool SupportsEmbeddings => !string.IsNullOrWhiteSpace(_options.ResolveEmbeddingModel());

    public Task<LlmResponse> GenerateResponseAsync(
        LlmRequest request,
        CancellationToken cancellationToken) =>
        ExecuteChatAsync(request, structured: false, cancellationToken);

    public Task<LlmResponse> GenerateStructuredResponseAsync(
        LlmRequest request,
        CancellationToken cancellationToken) =>
        ExecuteChatAsync(request with { ResponseFormat = LlmResponseFormat.JsonObject }, structured: true, cancellationToken);

    public async Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken cancellationToken)
    {
        var embeddingModel = _options.ResolveEmbeddingModel();
        if (string.IsNullOrWhiteSpace(embeddingModel))
        {
            throw new LlmProviderException(
                $"El proveedor '{ProviderId}' no tiene modelo de embeddings configurado.",
                false);
        }

        var endpoint = _options.ResolveEndpoint();
        if (string.IsNullOrWhiteSpace(endpoint.BaseUrl))
        {
            throw new LlmProviderException("El proveedor de IA no tiene BaseUrl configurada.", false);
        }

        var payload = new Dictionary<string, object?>
        {
            ["model"] = embeddingModel,
            ["input"] = text,
        };
        var raw = await ExecuteHttpWithRetriesAsync(
            BuildUri(endpoint.BaseUrl, "embeddings"),
            payload,
            string.Empty,
            cancellationToken);
        using var document = JsonDocument.Parse(raw);
        if (!document.RootElement.TryGetProperty("data", out var data) ||
            data.ValueKind != JsonValueKind.Array ||
            data.GetArrayLength() == 0 ||
            !data[0].TryGetProperty("embedding", out var embeddingElement) ||
            embeddingElement.ValueKind != JsonValueKind.Array)
        {
            throw new LlmProviderException("El proveedor de IA devolvió embeddings con un formato inválido.", false);
        }

        return embeddingElement.EnumerateArray().Select(item => item.GetSingle()).ToArray();
    }

    private async Task<LlmResponse> ExecuteChatAsync(
        LlmRequest request,
        bool structured,
        CancellationToken cancellationToken)
    {
        if (request.Messages.Count == 0)
        {
            throw new LlmProviderException("La solicitud al proveedor de IA no contiene mensajes.", false);
        }

        var endpoint = _options.ResolveEndpoint();
        if (string.IsNullOrWhiteSpace(endpoint.BaseUrl))
        {
            throw new LlmProviderException(
                $"Falta configurar Ai:{_options.EndpointSectionName}:BaseUrl para el proveedor '{ProviderId}'.",
                false);
        }

        var taskOptions = _options.ResolveTask(request.Task, request.Temperature, request.MaxOutputTokens);
        var maxRetries = Math.Max(0, _options.MaxRetries);
        LlmProviderException? lastError = null;
        var attempts = 0;
        for (var attempt = 0; attempt <= maxRetries; attempt++)
        {
            attempts = attempt + 1;
            try
            {
                return await SendChatOnceAsync(
                    endpoint,
                    taskOptions,
                    request,
                    structured,
                    attempts,
                    cancellationToken);
            }
            catch (LlmProviderException exception) when (exception.IsTransient && attempt < maxRetries)
            {
                lastError = exception;
                var delayMs = Math.Max(0, _options.RetryBaseDelayMs) * (1 << Math.Min(attempt, 6));
                _logger.LogWarning(
                    exception,
                    "Reintento {Attempt}/{MaxRetries} del proveedor {Provider} para {Task} en {DelayMs}ms.",
                    attempt + 1,
                    maxRetries,
                    ProviderId,
                    request.Task,
                    delayMs);
                if (delayMs > 0)
                {
                    await Task.Delay(delayMs, cancellationToken);
                }
            }
        }

        throw lastError ?? new LlmProviderException("No se pudo completar la llamada al proveedor de IA.", true);
    }

    private async Task<LlmResponse> SendChatOnceAsync(
        AiProviderEndpointOptions endpoint,
        ResolvedAiTaskOptions taskOptions,
        LlmRequest request,
        bool structured,
        int attempt,
        CancellationToken cancellationToken)
    {
        var messages = new List<Dictionary<string, string>>();
        foreach (var message in request.Messages)
        {
            messages.Add(new Dictionary<string, string>
            {
                ["role"] = message.Role,
                ["content"] = message.Content,
            });
        }

        if (structured && !string.IsNullOrWhiteSpace(request.JsonSchema))
        {
            messages.Add(new Dictionary<string, string>
            {
                ["role"] = "system",
                ["content"] = "Devuelve exclusivamente JSON válido que cumpla este esquema: " + request.JsonSchema,
            });
        }

        var payload = new Dictionary<string, object?>
        {
            ["model"] = taskOptions.Model,
            ["temperature"] = taskOptions.Temperature,
            ["max_tokens"] = taskOptions.MaxOutputTokens,
            ["messages"] = messages,
        };
        if (structured || request.ResponseFormat == LlmResponseFormat.JsonObject)
        {
            payload["response_format"] = new Dictionary<string, object?> { ["type"] = "json_object" };
        }

        var raw = await SendOnceAsync(
            BuildUri(endpoint.BaseUrl!, "chat/completions"),
            payload,
            endpoint.ApiKey,
            cancellationToken);

        using var document = JsonDocument.Parse(raw);
        if (!document.RootElement.TryGetProperty("choices", out var choices) ||
            choices.ValueKind != JsonValueKind.Array ||
            choices.GetArrayLength() == 0 ||
            !choices[0].TryGetProperty("message", out var messageElement) ||
            !messageElement.TryGetProperty("content", out var contentElement))
        {
            throw new LlmProviderException("El proveedor de IA devolvió una respuesta sin contenido.", true);
        }

        var content = contentElement.GetString();
        if (string.IsNullOrWhiteSpace(content))
        {
            throw new LlmProviderException("El proveedor de IA devolvió una respuesta vacía.", true);
        }

        if (structured)
        {
            try
            {
                using var _ = JsonDocument.Parse(content);
            }
            catch (JsonException exception)
            {
                throw new LlmProviderException("El proveedor de IA no devolvió JSON válido en una respuesta estructurada.", true, exception);
            }
        }

        long inputTokens = 0;
        long outputTokens = 0;
        if (document.RootElement.TryGetProperty("usage", out var usage))
        {
            inputTokens = ReadLong(usage, "prompt_tokens") ?? ReadLong(usage, "input_tokens") ?? 0;
            outputTokens = ReadLong(usage, "completion_tokens") ?? ReadLong(usage, "output_tokens") ?? 0;
        }

        return new LlmResponse(
            content,
            ProviderId,
            taskOptions.Model,
            inputTokens,
            outputTokens,
            _options.EstimateCost(inputTokens, outputTokens),
            attempt);
    }

    private async Task<string> ExecuteHttpWithRetriesAsync(
        Uri uri,
        Dictionary<string, object?> payload,
        string apiKey,
        CancellationToken cancellationToken)
    {
        var maxRetries = Math.Max(0, _options.MaxRetries);
        LlmProviderException? lastError = null;
        for (var attempt = 0; attempt <= maxRetries; attempt++)
        {
            try
            {
                return await SendOnceAsync(uri, payload, apiKey, cancellationToken);
            }
            catch (LlmProviderException exception) when (exception.IsTransient && attempt < maxRetries)
            {
                lastError = exception;
                var delayMs = Math.Max(0, _options.RetryBaseDelayMs) * (1 << Math.Min(attempt, 6));
                _logger.LogWarning(exception, "Reintento {Attempt} del proveedor {Provider}.", attempt + 1, ProviderId);
                if (delayMs > 0)
                {
                    await Task.Delay(delayMs, cancellationToken);
                }
            }
        }

        throw lastError ?? new LlmProviderException("No se pudo completar la llamada al proveedor de IA.", true);
    }

    private async Task<string> SendOnceAsync(
        Uri uri,
        Dictionary<string, object?> payload,
        string? apiKey,
        CancellationToken cancellationToken)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var timeoutSeconds = Math.Clamp(_options.TimeoutSeconds, 1, 300);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

        using var request = new HttpRequestMessage(HttpMethod.Post, uri)
        {
            Content = JsonContent.Create(payload),
        };
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        }

        try
        {
            using var response = await _httpClient.SendAsync(request, timeoutCts.Token);
            var raw = await response.Content.ReadAsStringAsync(timeoutCts.Token);
            if (!response.IsSuccessStatusCode)
            {
                var status = (int)response.StatusCode;
                var transient = status is 408 or 409 or 429 or >= 500;
                var detail = raw.Length > 300 ? raw[..300] : raw;
                throw new LlmProviderException(
                    $"El proveedor de IA respondió {status}: {detail}",
                    transient);
            }

            return raw;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && timeoutCts.IsCancellationRequested)
        {
            throw new LlmProviderException(
                $"El proveedor de IA superó el tiempo máximo de {timeoutSeconds} segundos.",
                true);
        }
        catch (HttpRequestException exception)
        {
            throw new LlmProviderException(
                $"No se pudo contactar con el proveedor de IA: {exception.Message}",
                true,
                exception);
        }
    }

    private static Uri BuildUri(string baseUrl, string path)
    {
        var normalized = baseUrl.TrimEnd('/') + "/";
        return new Uri(new Uri(normalized), path);
    }

    private static long? ReadLong(JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out var value) && value.TryGetInt64(out var parsed)
            ? parsed
            : null;
}
