using System.Net;
using System.Text;
using System.Text.Json;
using Agora.Modules.Ai.Application.Abstractions;
using Agora.Modules.Ai.Application.Configuration;
using Agora.Modules.Ai.Application.Llm;
using Agora.Modules.Ai.Domain;
using Agora.Modules.Ai.Infrastructure.Providers;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Agora.Api.Tests;

public sealed class OpenAiCompatibleProviderTests
{
    [Fact]
    public async Task LlmProvider_CharacterDialogue_SendsHistoryAsSeparateTurnsAndCalculatesCost()
    {
        string? capturedBody = null;
        Uri? capturedUri = null;
        string? authorization = null;
        var handler = new RecordingHandler(async request =>
        {
            capturedUri = request.RequestUri;
            authorization = request.Headers.Authorization?.ToString();
            capturedBody = await request.Content!.ReadAsStringAsync();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"choices":[{"message":{"content":"Hola de nuevo"}}],"usage":{"prompt_tokens":11,"completion_tokens":3}}""",
                    Encoding.UTF8,
                    "application/json"),
            };
        });
        using var httpClient = new HttpClient(handler);
        var options = CreateOptions("deepseek", "https://example.test/v1", "test-model", "test-key");
        options.Pricing.InputPerMillionUsd = 1;
        options.Pricing.OutputPerMillionUsd = 2;
        var provider = new OpenAiCompatibleLlmProvider(
            httpClient,
            Options.Create(options),
            NullLogger<OpenAiCompatibleLlmProvider>.Instance);
        var legacyProvider = new LlmTextGenerationProvider(provider, Options.Create(options));
        var context = new AiCharacterDialogueContext(
            "astra",
            "Astra",
            "Guía de astronomía",
            29,
            "Curiosa",
            "Cercana",
            "Hola",
            "conocido",
            [
                new AiDialogueTurn("user", "Hola"),
                new AiDialogueTurn("assistant", "¡Hola! ¿Qué tal?"),
            ],
            ["Le gusta el cielo"]);
        var request = new AiGenerationRequest(
            AiCapability.CharacterDialogue,
            "Eres Astra, personaje de IA.",
            "¿Qué tal?",
            "Guía de astronomía",
            "conocido",
            0,
            [],
            context,
            "¿Qué tal?");

        var result = await legacyProvider.GenerateAsync(request, CancellationToken.None);

        Assert.Equal("Hola de nuevo", result.Content);
        Assert.Equal("deepseek", result.Provider);
        Assert.Equal("test-model", result.Model);
        Assert.Equal(11, result.InputUnits);
        Assert.Equal(3, result.OutputUnits);
        Assert.Equal(0.000017m, result.CostEstimateUsd);
        Assert.Equal(1, result.Attempts);
        Assert.Equal(new Uri("https://example.test/v1/chat/completions"), capturedUri);
        Assert.Equal("Bearer test-key", authorization);
        Assert.NotNull(capturedBody);
        using var document = JsonDocument.Parse(capturedBody);
        Assert.Equal("test-model", document.RootElement.GetProperty("model").GetString());
        var messages = document.RootElement.GetProperty("messages").EnumerateArray().ToArray();
        Assert.Equal(4, messages.Length);
        Assert.Equal("system", messages[0].GetProperty("role").GetString());
        Assert.Equal("Eres Astra, personaje de IA.", messages[0].GetProperty("content").GetString());
        Assert.Equal("user", messages[1].GetProperty("role").GetString());
        Assert.Equal("Hola", messages[1].GetProperty("content").GetString());
        Assert.Equal("assistant", messages[2].GetProperty("role").GetString());
        Assert.Equal("¡Hola! ¿Qué tal?", messages[2].GetProperty("content").GetString());
        Assert.Equal("user", messages[3].GetProperty("role").GetString());
        Assert.Equal("¿Qué tal?", messages[3].GetProperty("content").GetString());
    }

    [Fact]
    public async Task LlmProvider_StructuredResponse_RequestsJsonObjectAndRetriesInvalidJson()
    {
        var calls = 0;
        var bodies = new List<string>();
        var handler = new RecordingHandler(async request =>
        {
            calls++;
            bodies.Add(await request.Content!.ReadAsStringAsync());
            var content = calls == 1
                ? "esto no es json"
                : "{\"ok\":true}";
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    JsonSerializer.Serialize(new { choices = new[] { new { message = new { content } } } }),
                    Encoding.UTF8,
                    "application/json"),
            };
        });
        using var httpClient = new HttpClient(handler);
        var options = CreateOptions("openai-compatible", "https://example.test/v1", "model-x", "key-x");
        options.MaxRetries = 1;
        options.RetryBaseDelayMs = 0;
        var provider = new OpenAiCompatibleLlmProvider(
            httpClient,
            Options.Create(options),
            NullLogger<OpenAiCompatibleLlmProvider>.Instance);
        var request = new LlmRequest(
            LlmTaskKind.Explanation,
            [new LlmMessage("system", "Devuelve JSON."), new LlmMessage("user", "Explica la gravedad.")],
            ResponseFormat: LlmResponseFormat.JsonObject,
            JsonSchema: "{\"type\":\"object\"}");

        var result = await provider.GenerateStructuredResponseAsync(request, CancellationToken.None);

        Assert.Equal("{\"ok\":true}", result.Content);
        Assert.Equal(2, result.Attempts);
        Assert.Equal(2, calls);
        using var firstPayload = JsonDocument.Parse(bodies[0]);
        Assert.Equal("json_object", firstPayload.RootElement.GetProperty("response_format").GetProperty("type").GetString());
        var messages = firstPayload.RootElement.GetProperty("messages").EnumerateArray().ToArray();
        Assert.Equal(3, messages.Length);
        Assert.Contains("esquema", messages[2].GetProperty("content").GetString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task LlmProvider_RetriesTransientErrors_ButNotUnauthorized()
    {
        var calls = 0;
        var handler = new RecordingHandler(request =>
        {
            calls++;
            if (calls == 1)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)
                {
                    Content = new StringContent("fallo temporal", Encoding.UTF8, "text/plain"),
                });
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"choices":[{"message":{"content":"recuperado"}}]}""",
                    Encoding.UTF8,
                    "application/json"),
            });
        });
        using var httpClient = new HttpClient(handler);
        var options = CreateOptions("openai-compatible", "https://example.test/v1", "model-x", "key-x");
        options.MaxRetries = 1;
        options.RetryBaseDelayMs = 0;
        var provider = new OpenAiCompatibleLlmProvider(
            httpClient,
            Options.Create(options),
            NullLogger<OpenAiCompatibleLlmProvider>.Instance);

        var result = await provider.GenerateResponseAsync(
            new LlmRequest(LlmTaskKind.CharacterDialogue, [new LlmMessage("user", "Hola")]),
            CancellationToken.None);

        Assert.Equal("recuperado", result.Content);
        Assert.Equal(2, result.Attempts);
        Assert.Equal(2, calls);

        var unauthorizedHandler = new RecordingHandler(_ =>
        {
            calls++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized)
            {
                Content = new StringContent("no autorizado", Encoding.UTF8, "text/plain"),
            });
        });
        using var unauthorizedClient = new HttpClient(unauthorizedHandler);
        var unauthorizedProvider = new OpenAiCompatibleLlmProvider(
            unauthorizedClient,
            Options.Create(options),
            NullLogger<OpenAiCompatibleLlmProvider>.Instance);
        var before = calls;
        var exception = await Assert.ThrowsAsync<LlmProviderException>(() => unauthorizedProvider.GenerateResponseAsync(
            new LlmRequest(LlmTaskKind.CharacterDialogue, [new LlmMessage("user", "Hola")]),
            CancellationToken.None));
        Assert.False(exception.IsTransient);
        Assert.Equal(before + 1, calls);
    }

    [Fact]
    public async Task LlmProvider_Embeddings_WhenConfigured()
    {
        string? capturedBody = null;
        var handler = new RecordingHandler(async request =>
        {
            capturedBody = await request.Content!.ReadAsStringAsync();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"data":[{"embedding":[0.1,0.2,0.3]}]}""",
                    Encoding.UTF8,
                    "application/json"),
            };
        });
        using var httpClient = new HttpClient(handler);
        var options = CreateOptions("openai-compatible", "https://example.test/v1", "model-x", "key-x");
        options.OpenAiCompatible.EmbeddingModel = "embed-model";
        var provider = new OpenAiCompatibleLlmProvider(
            httpClient,
            Options.Create(options),
            NullLogger<OpenAiCompatibleLlmProvider>.Instance);
        Assert.True(provider.SupportsEmbeddings);

        var embedding = await provider.GenerateEmbeddingAsync("texto de prueba", CancellationToken.None);

        Assert.Equal([0.1f, 0.2f, 0.3f], embedding);
        Assert.NotNull(capturedBody);
        using var document = JsonDocument.Parse(capturedBody);
        Assert.Equal("embed-model", document.RootElement.GetProperty("model").GetString());
    }

    [Fact]
    public async Task LlmTextGenerationProvider_Explanation_UsesStructuredRequest()
    {
        string? capturedBody = null;
        var handler = new RecordingHandler(async request =>
        {
            capturedBody = await request.Content!.ReadAsStringAsync();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"choices":[{"message":{"content":"{\"title\":\"T\",\"explanation\":\"Explicación válida\",\"keyPoints\":[\"Punto\"]}"}}]}""",
                    Encoding.UTF8,
                    "application/json"),
            };
        });
        using var httpClient = new HttpClient(handler);
        var options = CreateOptions("openai-compatible", "https://example.test/v1", "model-x", "key-x");
        var provider = new LlmTextGenerationProvider(
            new OpenAiCompatibleLlmProvider(httpClient, Options.Create(options), NullLogger<OpenAiCompatibleLlmProvider>.Instance),
            Options.Create(options));
        var request = new AiGenerationRequest(
            AiCapability.Explanation,
            "Devuelve JSON.",
            "Explica la gravedad.",
            "gravedad",
            "basico",
            0,
            [],
            null,
            null);

        var result = await provider.GenerateAsync(request, CancellationToken.None);

        Assert.Contains("Explicación válida", result.Content, StringComparison.Ordinal);
        Assert.NotNull(capturedBody);
        using var document = JsonDocument.Parse(capturedBody);
        Assert.Equal("json_object", document.RootElement.GetProperty("response_format").GetProperty("type").GetString());
        var messages = document.RootElement.GetProperty("messages").EnumerateArray().ToArray();
        Assert.Equal(2, messages.Length);
        Assert.Equal("system", messages[0].GetProperty("role").GetString());
        Assert.Equal("Explica la gravedad.", messages[1].GetProperty("content").GetString());
    }

    [Fact]
    public async Task GuardedLlmProvider_EnforcesInputLimitRateLimitBudgetAndDeduplicates()
    {
        var inner = new CountingLlmProvider();
        var options = CreateOptions("openai-compatible", "https://example.test/v1", "model-x", "key-x");
        options.MaxInputCharacters = 50;
        options.MaxRequestsPerMinute = 0;
        options.MaxDailyBudgetUsd = 0;
        var repository = new FakeAiRepository();
        var guard = new GuardedLlmProvider(
            inner,
            Options.Create(options),
            repository,
            TimeProvider.System,
            new LlmRateLimiter(TimeProvider.System),
            new LlmDuplicateRequestGuard(),
            NullLogger<GuardedLlmProvider>.Instance);

        var tooLong = await Assert.ThrowsAsync<LlmProviderException>(() => guard.GenerateResponseAsync(
            new LlmRequest(LlmTaskKind.CharacterDialogue, [new LlmMessage("user", new string('x', 100))]),
            CancellationToken.None));
        Assert.False(tooLong.IsTransient);
        Assert.Equal(0, inner.Calls);

        var request = new LlmRequest(LlmTaskKind.CharacterDialogue, [new LlmMessage("user", "Hola")]);
        await Task.WhenAll(
            guard.GenerateResponseAsync(request, CancellationToken.None),
            guard.GenerateResponseAsync(request, CancellationToken.None));
        Assert.Equal(1, inner.Calls);

        options.MaxInputCharacters = 1000;
        options.MaxRequestsPerMinute = 1;
        var limited = new GuardedLlmProvider(
            new CountingLlmProvider(),
            Options.Create(options),
            repository,
            TimeProvider.System,
            new LlmRateLimiter(TimeProvider.System),
            new LlmDuplicateRequestGuard(),
            NullLogger<GuardedLlmProvider>.Instance);
        await limited.GenerateResponseAsync(request, CancellationToken.None);
        var rateException = await Assert.ThrowsAsync<LlmProviderException>(() =>
            limited.GenerateResponseAsync(
                new LlmRequest(LlmTaskKind.CharacterDialogue, [new LlmMessage("user", "Otro")]),
                CancellationToken.None));
        Assert.Contains("límite", rateException.Message, StringComparison.OrdinalIgnoreCase);

        options.MaxRequestsPerMinute = 0;
        options.Pricing.InputPerMillionUsd = 100;
        options.Pricing.OutputPerMillionUsd = 100;
        options.MaxDailyBudgetUsd = 0.000001m;
        repository.Logs.Add(new AiUsageLog(
            Guid.NewGuid(),
            null,
            AiCapability.CharacterDialogue,
            "fake",
            "model-x",
            true,
            10,
            100,
            100,
            1m,
            null,
            DateTimeOffset.UtcNow));
        var budgetInner = new CountingLlmProvider();
        var budgetGuard = new GuardedLlmProvider(
            budgetInner,
            Options.Create(options),
            repository,
            TimeProvider.System,
            new LlmRateLimiter(TimeProvider.System),
            new LlmDuplicateRequestGuard(),
            NullLogger<GuardedLlmProvider>.Instance);
        var budgetException = await Assert.ThrowsAsync<LlmProviderException>(() =>
            budgetGuard.GenerateResponseAsync(request, CancellationToken.None));
        Assert.Contains("presupuesto", budgetException.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, budgetInner.Calls);
    }

    private static AiOptions CreateOptions(string provider, string baseUrl, string model, string apiKey) =>
        new()
        {
            Provider = provider,
            DefaultModel = model,
            DefaultTemperature = 0.7,
            DefaultMaxOutputTokens = 256,
            TimeoutSeconds = 5,
            MaxRetries = 0,
            RetryBaseDelayMs = 0,
            MaxRequestsPerMinute = 0,
            MaxInputCharacters = 10000,
            MaxDailyBudgetUsd = 0,
            OpenAiCompatible = new AiProviderEndpointOptions
            {
                BaseUrl = baseUrl,
                ApiKey = apiKey,
                Model = model,
            },
            DeepSeek = new AiProviderEndpointOptions
            {
                BaseUrl = baseUrl,
                ApiKey = apiKey,
                Model = model,
            },
        };

    private sealed class RecordingHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> handler) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            handler(request);
    }

    private sealed class CountingLlmProvider : ILLMProvider
    {
        private int _calls;

        public int Calls => _calls;

        public string ProviderId => "fake";

        public bool SupportsEmbeddings => true;

        public async Task<LlmResponse> GenerateResponseAsync(LlmRequest request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _calls);
            await Task.Delay(30, cancellationToken);
            return new LlmResponse("ok", "fake", "model-x", 2, 1, 0m, 1);
        }

        public async Task<LlmResponse> GenerateStructuredResponseAsync(LlmRequest request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _calls);
            await Task.Delay(30, cancellationToken);
            return new LlmResponse("{}", "fake", "model-x", 2, 1, 0m, 1);
        }

        public Task<float[]> GenerateEmbeddingAsync(string text, CancellationToken cancellationToken) =>
            Task.FromResult(new float[] { 0.1f });
    }

    private sealed class FakeAiRepository : IAiRepository
    {
        public List<AiUsageLog> Logs { get; } = [];

        public Task<IReadOnlyList<AiUsageLog>> GetUsageLogsSinceAsync(
            DateTimeOffset since,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<AiUsageLog>>(Logs.Where(log => log.CreatedAt >= since).ToList());

        public Task<IReadOnlyList<AiCharacter>> GetCharactersAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<AiCharacter>>([]);

        public Task<AiCharacter?> GetCharacterAsync(Guid characterId, CancellationToken cancellationToken) =>
            Task.FromResult<AiCharacter?>(null);

        public Task<AiCharacter?> GetCharacterByCodeAsync(string code, CancellationToken cancellationToken) =>
            Task.FromResult<AiCharacter?>(null);

        public Task<AiCharacterRelationship?> GetRelationshipAsync(Guid userId, Guid characterId, CancellationToken cancellationToken) =>
            Task.FromResult<AiCharacterRelationship?>(null);

        public Task AddRelationshipAsync(AiCharacterRelationship relationship, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<IReadOnlyList<AiConversationMessage>> GetRecentMessagesAsync(Guid userId, Guid characterId, int take, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<AiConversationMessage>>([]);

        public Task AddMessageAsync(AiConversationMessage message, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<IReadOnlyList<AiCharacterMemory>> GetMemoriesAsync(Guid userId, Guid characterId, int take, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<AiCharacterMemory>>([]);

        public Task<IReadOnlyList<AiCharacterMemory>> GetAllMemoriesAsync(Guid userId, Guid characterId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<AiCharacterMemory>>([]);

        public Task AddMemoryAsync(AiCharacterMemory memory, CancellationToken cancellationToken) => Task.CompletedTask;

        public void RemoveMemories(IEnumerable<AiCharacterMemory> memories)
        {
        }

        public Task RemoveMessagesAsync(Guid userId, Guid characterId, CancellationToken cancellationToken) => Task.CompletedTask;

        public void RemoveRelationship(AiCharacterRelationship relationship)
        {
        }

        public void AddUsageLog(AiUsageLog log) => Logs.Add(log);

        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
