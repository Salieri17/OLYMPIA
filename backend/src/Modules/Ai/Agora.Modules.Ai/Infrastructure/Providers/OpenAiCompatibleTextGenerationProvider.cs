using System.Net.Http.Json;
using System.Text.Json;
using Agora.Modules.Ai.Application.Abstractions;
using Microsoft.Extensions.Configuration;

namespace Agora.Modules.Ai.Infrastructure.Providers;

/// <summary>
/// Adaptador opcional para proveedores compatibles con la API de chat completions
/// (OpenAI, Ollama, LM Studio, vLLM, etc.). Se activa con Ai:Provider=openai-compatible.
/// </summary>
public sealed class OpenAiCompatibleTextGenerationProvider : ITextGenerationProvider
{
    private readonly HttpClient _httpClient;
    private readonly string _model;
    private readonly double _temperature;
    private readonly int _maxTokens;

    public OpenAiCompatibleTextGenerationProvider(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _model = configuration["Ai:OpenAiCompatible:Model"] ?? "gpt-4o-mini";
        _temperature = configuration.GetValue<double?>("Ai:OpenAiCompatible:Temperature") ?? 0.8;
        _maxTokens = configuration.GetValue("Ai:OpenAiCompatible:MaxTokens", 900);
    }

    public string ProviderId => "openai-compatible";

    public string ModelId => _model;

    public async Task<AiGenerationResult> GenerateAsync(
        AiGenerationRequest request,
        CancellationToken cancellationToken)
    {
        var payload = new
        {
            model = _model,
            temperature = _temperature,
            max_tokens = _maxTokens,
            messages = new[]
            {
                new { role = "system", content = request.SystemPrompt },
                new { role = "user", content = request.UserPrompt },
            },
        };

        using var response = await _httpClient.PostAsJsonAsync("chat/completions", payload, cancellationToken);
        var raw = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var detail = raw.Length > 300 ? raw[..300] : raw;
            throw new HttpRequestException($"El proveedor de IA respondió {(int)response.StatusCode}: {detail}");
        }

        using var document = JsonDocument.Parse(raw);
        var content = document.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();
        if (string.IsNullOrWhiteSpace(content))
        {
            throw new InvalidOperationException("El proveedor de IA devolvió una respuesta vacía.");
        }

        long inputUnits = 0;
        long outputUnits = 0;
        if (document.RootElement.TryGetProperty("usage", out var usage))
        {
            if (usage.TryGetProperty("prompt_tokens", out var promptTokens) && promptTokens.TryGetInt64(out var input))
            {
                inputUnits = input;
            }

            if (usage.TryGetProperty("completion_tokens", out var completionTokens) &&
                completionTokens.TryGetInt64(out var output))
            {
                outputUnits = output;
            }
        }

        return new AiGenerationResult(content, ProviderId, _model, inputUnits, outputUnits);
    }
}
