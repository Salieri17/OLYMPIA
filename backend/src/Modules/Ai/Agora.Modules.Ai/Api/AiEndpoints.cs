using System.Security.Claims;
using Agora.Modules.Ai.Application.Abstractions;
using Agora.Modules.Ai.Application.Characters;
using Agora.Modules.Ai.Application.Common;
using Agora.Modules.Ai.Application.Content;
using Agora.Modules.Ai.Application.Contracts;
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
        services.AddSingleton<ICharacterPromptCatalog>(new FileCharacterPromptCatalog(
            Path.Combine(AppContext.BaseDirectory, "Prompts")));

        var providerName = configuration["Ai:Provider"] ?? "local";
        if (providerName.Equals("openai-compatible", StringComparison.OrdinalIgnoreCase))
        {
            var baseUrl = configuration["Ai:OpenAiCompatible:BaseUrl"]
                ?? throw new InvalidOperationException(
                    "Configura Ai:OpenAiCompatible:BaseUrl cuando Ai:Provider es openai-compatible.");
            services.AddHttpClient<ITextGenerationProvider, OpenAiCompatibleTextGenerationProvider>((serviceProvider, client) =>
            {
                var config = serviceProvider.GetRequiredService<IConfiguration>();
                var normalizedBaseUrl = baseUrl.EndsWith('/') ? baseUrl : baseUrl + "/";
                client.BaseAddress = new Uri(normalizedBaseUrl);
                var apiKey = config["Ai:OpenAiCompatible:ApiKey"];
                if (!string.IsNullOrWhiteSpace(apiKey))
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
                }

                client.Timeout = TimeSpan.FromSeconds(60);
            });
        }
        else
        {
            services.AddSingleton<ITextGenerationProvider, LocalTemplateTextGenerationProvider>();
        }

        return services;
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
