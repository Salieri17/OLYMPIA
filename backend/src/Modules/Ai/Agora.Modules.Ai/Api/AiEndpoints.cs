using System.Diagnostics;
using System.Security.Claims;
using Agora.Modules.Ai.Application.Abstractions;
using Agora.Modules.Ai.Application.Characters;
using Agora.Modules.Ai.Application.Common;
using Agora.Modules.Ai.Application.Configuration;
using Agora.Modules.Ai.Application.Content;
using Agora.Modules.Ai.Application.Contracts;
using Agora.Modules.Ai.Application.Llm;
using Agora.Modules.Ai.Application.Social;
using Agora.Modules.Ai.Infrastructure.Persistence;
using Agora.Modules.Ai.Infrastructure.Providers;
using Agora.Modules.Identity.Domain;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Agora.Modules.Ai.Api;

public static class AiApiExtensions
{
    public static IServiceCollection AddAiModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("La cadena de conexión 'ConnectionStrings:Default' es obligatoria.");

        services.AddDbContext<AiDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IAiRepository, AiRepository>();
        services.AddScoped<AiContentService>();
        services.AddScoped<AiCharacterService>();
        services.AddScoped<IAiSocialTextService, AiSocialTextService>();
        services.AddSingleton<ICharacterPromptCatalog>(new FileCharacterPromptCatalog(
            Path.Combine(AppContext.BaseDirectory, "Prompts")));

        var aiOptions = configuration.GetSection("Ai").Get<AiOptions>() ?? new AiOptions();
        aiOptions.Provider = (aiOptions.Provider ?? "local").Trim().ToLowerInvariant();
        if (aiOptions.Provider is not ("local" or "deepseek" or "openai-compatible"))
        {
            throw new InvalidOperationException(
                $"Proveedor de IA no soportado: '{aiOptions.Provider}'. Usa 'local', 'deepseek' u 'openai-compatible'.");
        }

        if (aiOptions.Provider == "deepseek")
        {
            if (string.IsNullOrWhiteSpace(aiOptions.DeepSeek.BaseUrl))
            {
                aiOptions.DeepSeek.BaseUrl = "https://api.deepseek.com";
            }

            if (string.IsNullOrWhiteSpace(aiOptions.DeepSeek.ApiKey))
            {
                aiOptions.DeepSeek.ApiKey = Environment.GetEnvironmentVariable("DEEPSEEK_API_KEY");
            }

            if (string.IsNullOrWhiteSpace(aiOptions.DeepSeek.ApiKey))
            {
                throw new InvalidOperationException(
                    "Configura Ai:DeepSeek:ApiKey (o la variable DEEPSEEK_API_KEY) para usar el proveedor DeepSeek.");
            }

            EnsureModelConfigured(aiOptions, "DeepSeek");
        }
        else if (aiOptions.Provider == "openai-compatible")
        {
            if (string.IsNullOrWhiteSpace(aiOptions.OpenAiCompatible.BaseUrl))
            {
                throw new InvalidOperationException(
                    "Configura Ai:OpenAiCompatible:BaseUrl cuando Ai:Provider es openai-compatible.");
            }

            if (string.IsNullOrWhiteSpace(aiOptions.OpenAiCompatible.ApiKey))
            {
                aiOptions.OpenAiCompatible.ApiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
            }

            EnsureModelConfigured(aiOptions, "OpenAiCompatible");
        }

        services.AddSingleton<IOptions<AiOptions>>(Options.Create(aiOptions));
        if (aiOptions.Provider == "local")
        {
            services.AddSingleton<ITextGenerationProvider, LocalDialogueTextGenerationProvider>();
        }
        else
        {
            services.AddSingleton<LlmRateLimiter>();
            services.AddSingleton<LlmDuplicateRequestGuard>();
            services.AddHttpClient<OpenAiCompatibleLlmProvider>(client =>
            {
                client.Timeout = Timeout.InfiniteTimeSpan;
            });
            services.AddScoped<ILLMProvider>(serviceProvider => new GuardedLlmProvider(
                serviceProvider.GetRequiredService<OpenAiCompatibleLlmProvider>(),
                serviceProvider.GetRequiredService<IOptions<AiOptions>>(),
                serviceProvider.GetRequiredService<IAiRepository>(),
                serviceProvider.GetRequiredService<TimeProvider>(),
                serviceProvider.GetRequiredService<LlmRateLimiter>(),
                serviceProvider.GetRequiredService<LlmDuplicateRequestGuard>(),
                serviceProvider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<GuardedLlmProvider>>()));
            services.AddScoped<ITextGenerationProvider, LlmTextGenerationProvider>();
        }

        return services;
    }

    private static void EnsureModelConfigured(AiOptions aiOptions, string sectionName)
    {
        var endpoint = aiOptions.Provider == "deepseek" ? aiOptions.DeepSeek : aiOptions.OpenAiCompatible;
        var hasTaskModel = aiOptions.Tasks.Values.Any(task => !string.IsNullOrWhiteSpace(task.Model));
        if (string.IsNullOrWhiteSpace(aiOptions.DefaultModel) &&
            string.IsNullOrWhiteSpace(endpoint.Model) &&
            !hasTaskModel)
        {
            throw new InvalidOperationException(
                $"Configura un modelo para el proveedor de IA: Ai:{sectionName}:Model, Ai:DefaultModel o Ai:Tasks:<Tarea>:Model.");
        }
    }

    public static IEndpointRouteBuilder MapAiEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var ai = endpoints.MapGroup("/api/ai").WithTags("AI");

        ai.MapPost("/explanations", async (
                ExplanationRequest request,
                ClaimsPrincipal principal,
                AiContentService contentService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                return ToResult(await contentService.GenerateExplanationAsync(userId.Value, request, cancellationToken));
            })
            .RequireAuthorization(Permissions.AiUse)
            .WithName("GenerateExplanation")
            .WithSummary("Genera una explicación educativa etiquetada como IA, opcionalmente basada en un documento privado.");

        ai.MapPost("/quizzes", async (
                QuizRequest request,
                ClaimsPrincipal principal,
                AiContentService contentService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                return ToResult(await contentService.GenerateQuizAsync(userId.Value, request, cancellationToken));
            })
            .RequireAuthorization(Permissions.AiUse)
            .WithName("GenerateQuiz")
            .WithSummary("Genera un quiz de opción múltiple validado y etiquetado como IA.");

        ai.MapGet("/characters", async (
                AiCharacterService characterService,
                CancellationToken cancellationToken) =>
                Results.Ok(await characterService.GetCharactersAsync(cancellationToken)))
            .RequireAuthorization(Permissions.AiRead)
            .WithName("GetAiCharacters")
            .WithSummary("Lista los personajes IA con identidad canónica.");

        ai.MapGet("/characters/{id:guid}", async (
                Guid id,
                AiCharacterService characterService,
                CancellationToken cancellationToken) =>
            {
                var character = await characterService.GetCharacterAsync(id, cancellationToken);
                return character is null
                    ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Personaje no encontrado")
                    : Results.Ok(character);
            })
            .RequireAuthorization(Permissions.AiRead)
            .WithName("GetAiCharacter")
            .WithSummary("Devuelve un personaje IA por identificador.");

        ai.MapGet("/characters/{id:guid}/conversation", async (
                Guid id,
                ClaimsPrincipal principal,
                AiCharacterService characterService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                return ToResult(await characterService.GetConversationAsync(userId.Value, id, cancellationToken));
            })
            .RequireAuthorization(Permissions.AiRead)
            .WithName("GetAiCharacterConversation")
            .WithSummary("Devuelve la conversación, relación y memoria del usuario con un personaje IA.");

        ai.MapPost("/characters/{id:guid}/chat", async (
                Guid id,
                ChatRequest request,
                ClaimsPrincipal principal,
                AiCharacterService characterService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                return ToResult(await characterService.ChatAsync(userId.Value, id, request, cancellationToken));
            })
            .RequireAuthorization(Permissions.AiUse)
            .WithName("ChatWithAiCharacter")
            .WithSummary("Envía un mensaje a un personaje IA con memoria acotada y relación actualizada.");

        ai.MapDelete("/characters/{id:guid}/conversation", async (
                Guid id,
                ClaimsPrincipal principal,
                AiCharacterService characterService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                var cleared = await characterService.ClearConversationAsync(userId.Value, id, cancellationToken);
                return cleared
                    ? Results.NoContent()
                    : Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Personaje no encontrado");
            })
            .RequireAuthorization(Permissions.AiUse)
            .WithName("ClearAiCharacterConversation")
            .WithSummary("Borra la conversación, memoria y relación del usuario con un personaje IA.");

        ai.MapGet("/provider", (
                IOptions<AiOptions> options,
                IServiceProvider serviceProvider) =>
            {
                var value = options.Value;
                var llmProvider = serviceProvider.GetService<ILLMProvider>();
                var provider = value.Provider == "local"
                    ? "local-dialogue"
                    : llmProvider?.ProviderId ?? value.Provider;
                return Results.Ok(new AiProviderStatusResponse(
                    provider,
                    value.Provider == "local",
                    value.DefaultModel ?? value.ResolveEndpoint().Model,
                    llmProvider?.SupportsEmbeddings ?? false,
                    !string.IsNullOrWhiteSpace(value.ResolveEmbeddingModel()),
                    value.TimeoutSeconds,
                    value.MaxRetries,
                    value.MaxRequestsPerMinute,
                    value.MaxInputCharacters,
                    value.MaxDailyBudgetUsd,
                    value.Tasks
                        .Where(pair => !string.IsNullOrWhiteSpace(pair.Value.Model))
                        .ToDictionary(pair => pair.Key, pair => pair.Value.Model!)));
            })
            .RequireAuthorization(Permissions.AiRead)
            .WithName("GetAiProviderStatus")
            .WithSummary("Muestra el proveedor LLM configurado, modelos por tarea y límites sin exponer claves.");

        ai.MapPost("/provider/test", async (
                IServiceProvider serviceProvider,
                CancellationToken cancellationToken) =>
            {
                var llmProvider = serviceProvider.GetService<ILLMProvider>();
                if (llmProvider is null)
                {
                    return Results.Ok(new AiProviderTestResponse(
                        false,
                        "local-dialogue",
                        "local",
                        null,
                        0,
                        0,
                        0,
                        0m,
                        0,
                        "El proveedor local no requiere conexión externa."));
                }

                var stopwatch = Stopwatch.StartNew();
                try
                {
                    var response = await llmProvider.GenerateResponseAsync(
                        new LlmRequest(
                            LlmTaskKind.Diagnostic,
                            [
                                new LlmMessage("system", "Eres una prueba de conexión. Responde solo con: OK"),
                                new LlmMessage("user", "Responde exactamente: OK"),
                            ],
                            MaxOutputTokens: 16),
                        cancellationToken);
                    stopwatch.Stop();
                    return Results.Ok(new AiProviderTestResponse(
                        true,
                        response.Provider,
                        response.Model,
                        response.Content,
                        (int)Math.Min(stopwatch.ElapsedMilliseconds, int.MaxValue),
                        response.InputTokens,
                        response.OutputTokens,
                        response.EstimatedCostUsd,
                        response.Attempts,
                        null));
                }
                catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
                {
                    stopwatch.Stop();
                    var message = exception is LlmProviderException ? exception.Message : "No se pudo conectar con el proveedor de IA.";
                    return Results.Ok(new AiProviderTestResponse(
                        false,
                        llmProvider.ProviderId,
                        string.Empty,
                        null,
                        (int)Math.Min(stopwatch.ElapsedMilliseconds, int.MaxValue),
                        0,
                        0,
                        0m,
                        0,
                        message));
                }
            })
            .RequireAuthorization(Permissions.AiUse)
            .WithName("TestAiProviderConnection")
            .WithSummary("Prueba real de conexión con el proveedor LLM configurado.");

        return endpoints;
    }

    private static IResult ToResult<T>(AiResult<T> result) =>
        result.Status switch
        {
            AiResultStatus.Ok => Results.Ok(result.Value),
            AiResultStatus.Invalid => Results.ValidationProblem(
                result.Errors.ToDictionary(pair => pair.Key, pair => pair.Value),
                title: "Datos no válidos"),
            AiResultStatus.NotFound => Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "No encontrado",
                detail: result.Message),
            AiResultStatus.BadGateway => Results.Problem(
                statusCode: StatusCodes.Status502BadGateway,
                title: "Respuesta de IA no válida",
                detail: result.Message),
            _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError),
        };

    private static Guid? GetUserId(ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : null;
    }
}
