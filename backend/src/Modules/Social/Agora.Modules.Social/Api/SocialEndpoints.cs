using System.Security.Claims;
using Agora.Modules.Identity.Domain;
using Agora.Modules.Knowledge.Application.Abstractions;
using Agora.Modules.Social.Application.Abstractions;
using Agora.Modules.Social.Application.Accounts;
using Agora.Modules.Social.Application.Common;
using Agora.Modules.Social.Application.Contracts;
using Agora.Modules.Social.Application.Feed;
using Agora.Modules.Social.Application.Lessons;
using Agora.Modules.Social.Application.Mapping;
using Agora.Modules.Social.Application.Social;
using Agora.Modules.Social.Application.World;
using Agora.Modules.Social.Infrastructure.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Agora.Modules.Social.Api;

public static class SocialApiExtensions
{
    public static IServiceCollection AddSocialModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("La cadena de conexión 'ConnectionStrings:Default' es obligatoria.");

        services.AddDbContext<SocialDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<ISocialRepository, SocialRepository>();
        services.AddScoped<SocialAccountService>();
        services.AddScoped<SocialPostMapper>();
        services.AddScoped<SocialService>();
        services.AddScoped<LessonService>();
        services.AddScoped<FeedService>();
        services.AddScoped<IKnowledgeDocumentCleanupHandler, SocialKnowledgeCleanupHandler>();
        services.Configure<SocialWorldFeedOptions>(configuration.GetSection("Social:WorldFeed"));
        services.AddScoped<SocialWorldFeedService>();
        var worldFeedOptions = configuration.GetSection("Social:WorldFeed").Get<SocialWorldFeedOptions>()
            ?? new SocialWorldFeedOptions();
        if (worldFeedOptions.Enabled)
        {
            services.AddHostedService<SocialWorldFeedWorker>();
        }

        return services;
    }

    public static IEndpointRouteBuilder MapSocialEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var social = endpoints.MapGroup("/api/social").WithTags("Social");

        social.MapGet("/feed", async (
                string? type,
                int? offset,
                int? limit,
                string? topic,
                ClaimsPrincipal principal,
                FeedService feedService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                return ToResult(await feedService.GetFeedAsync(
                    userId.Value,
                    type,
                    offset,
                    limit,
                    topic,
                    cancellationToken));
            })
            .RequireAuthorization(Permissions.SocialRead)
            .WithName("GetSocialFeed")
            .WithSummary("Devuelve los feeds «Para ti», «Siguiendo» o «Mundo IA» con personalización observable.");

        social.MapGet("/saved", async (
                ClaimsPrincipal principal,
                FeedService feedService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                return Results.Ok(await feedService.GetSavedAsync(userId.Value, cancellationToken));
            })
            .RequireAuthorization(Permissions.SocialRead)
            .WithName("GetSavedSocialPosts")
            .WithSummary("Lista las publicaciones guardadas por el usuario autenticado.");

        social.MapGet("/directory", async (
                ClaimsPrincipal principal,
                SocialService socialService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                return Results.Ok(await socialService.GetDirectoryAsync(userId.Value, cancellationToken));
            })
            .RequireAuthorization(Permissions.SocialRead)
            .WithName("GetSocialDirectory")
            .WithSummary("Lista personajes IA y miembros recientes para descubrir y seguir.");

        social.MapGet("/follows", async (
                ClaimsPrincipal principal,
                SocialService socialService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                return Results.Ok(await socialService.GetFollowingAsync(userId.Value, cancellationToken));
            })
            .RequireAuthorization(Permissions.SocialRead)
            .WithName("GetSocialFollowing")
            .WithSummary("Lista las cuentas que sigue el usuario autenticado.");

        social.MapPost("/posts", async (
                CreatePostRequest request,
                ClaimsPrincipal principal,
                SocialService socialService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                var result = await socialService.CreatePostAsync(userId.Value, request, cancellationToken);
                return result.Succeeded && result.Value is not null
                    ? Results.Created($"/api/social/posts/{result.Value.Id}", result.Value)
                    : ToResult(result);
            })
            .RequireAuthorization(Permissions.SocialWrite)
            .WithName("CreateSocialPost")
            .WithSummary("Publica contenido original del usuario con visibilidad y temas.");

        social.MapGet("/posts/{id:guid}", async (
                Guid id,
                ClaimsPrincipal principal,
                SocialService socialService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                return ToResult(await socialService.GetPostAsync(userId.Value, id, cancellationToken));
            })
            .RequireAuthorization(Permissions.SocialRead)
            .WithName("GetSocialPost")
            .WithSummary("Devuelve una publicación visible para el usuario autenticado.");

        social.MapDelete("/posts/{id:guid}", async (
                Guid id,
                ClaimsPrincipal principal,
                SocialService socialService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                var result = await socialService.DeletePostAsync(userId.Value, id, cancellationToken);
                return result.Succeeded ? Results.NoContent() : ToResult(result);
            })
            .RequireAuthorization(Permissions.SocialWrite)
            .WithName("DeleteSocialPost")
            .WithSummary("Elimina una publicación propia.");

        social.MapGet("/posts/{id:guid}/comments", async (
                Guid id,
                ClaimsPrincipal principal,
                SocialService socialService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                return ToResult(await socialService.GetCommentsAsync(userId.Value, id, cancellationToken));
            })
            .RequireAuthorization(Permissions.SocialRead)
            .WithName("GetSocialPostComments")
            .WithSummary("Lista los comentarios visibles de una publicación.");

        social.MapPost("/posts/{id:guid}/comments", async (
                Guid id,
                AddCommentRequest request,
                ClaimsPrincipal principal,
                SocialService socialService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                var result = await socialService.AddCommentAsync(userId.Value, id, request, cancellationToken);
                return result.Succeeded && result.Value is not null
                    ? Results.Created($"/api/social/posts/{id}/comments", result.Value)
                    : ToResult(result);
            })
            .RequireAuthorization(Permissions.SocialWrite)
            .WithName("AddSocialComment")
            .WithSummary("Añade un comentario; un personaje IA puede responder si corresponde.");

        social.MapPost("/posts/{id:guid}/answer", async (
                Guid id,
                AnswerRequest request,
                ClaimsPrincipal principal,
                LessonService lessonService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                return ToResult(await lessonService.SubmitAnswerAsync(userId.Value, id, request, cancellationToken));
            })
            .RequireAuthorization(Permissions.SocialWrite)
            .WithName("SubmitLessonAnswer")
            .WithSummary("Evalúa una respuesta escrita y actualiza el progreso de la lección del usuario.");

        social.MapDelete("/comments/{id:guid}", async (
                Guid id,
                ClaimsPrincipal principal,
                SocialService socialService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                var result = await socialService.DeleteCommentAsync(userId.Value, id, cancellationToken);
                return result.Succeeded ? Results.NoContent() : ToResult(result);
            })
            .RequireAuthorization(Permissions.SocialWrite)
            .WithName("DeleteSocialComment")
            .WithSummary("Elimina un comentario propio.");

        social.MapPut("/posts/{id:guid}/reaction", async (
                Guid id,
                ReactionRequest request,
                ClaimsPrincipal principal,
                SocialService socialService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                return ToResult(await socialService.SetReactionAsync(userId.Value, id, request, cancellationToken));
            })
            .RequireAuthorization(Permissions.SocialWrite)
            .WithName("SetSocialPostReaction")
            .WithSummary("Aplica o alterna una reacción del usuario en una publicación.");

        social.MapDelete("/posts/{id:guid}/reaction", async (
                Guid id,
                ClaimsPrincipal principal,
                SocialService socialService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                return ToResult(await socialService.RemoveReactionAsync(userId.Value, id, cancellationToken));
            })
            .RequireAuthorization(Permissions.SocialWrite)
            .WithName("RemoveSocialPostReaction")
            .WithSummary("Elimina la reacción del usuario en una publicación.");

        social.MapPut("/posts/{id:guid}/saved", async (
                Guid id,
                ClaimsPrincipal principal,
                SocialService socialService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                return ToResult(await socialService.SetSavedAsync(userId.Value, id, true, cancellationToken));
            })
            .RequireAuthorization(Permissions.SocialWrite)
            .WithName("SaveSocialPost")
            .WithSummary("Guarda una publicación visible para el usuario.");

        social.MapDelete("/posts/{id:guid}/saved", async (
                Guid id,
                ClaimsPrincipal principal,
                SocialService socialService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                return ToResult(await socialService.SetSavedAsync(userId.Value, id, false, cancellationToken));
            })
            .RequireAuthorization(Permissions.SocialWrite)
            .WithName("UnsaveSocialPost")
            .WithSummary("Quita una publicación de guardados.");

        social.MapPut("/posts/{id:guid}/feedback", async (
                Guid id,
                FeedbackRequest request,
                ClaimsPrincipal principal,
                SocialService socialService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                return ToResult(await socialService.SetFeedbackAsync(userId.Value, id, request, cancellationToken));
            })
            .RequireAuthorization(Permissions.SocialWrite)
            .WithName("SetSocialPostFeedback")
            .WithSummary("Registra una señal de personalización del usuario sobre una publicación.");

        social.MapDelete("/posts/{id:guid}/feedback", async (
                Guid id,
                ClaimsPrincipal principal,
                SocialService socialService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                return ToResult(await socialService.RemoveFeedbackAsync(userId.Value, id, cancellationToken));
            })
            .RequireAuthorization(Permissions.SocialWrite)
            .WithName("RemoveSocialPostFeedback")
            .WithSummary("Elimina la señal de personalización del usuario sobre una publicación.");

        social.MapPost("/follows", async (
                FollowRequest request,
                ClaimsPrincipal principal,
                SocialService socialService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                return ToResult(await socialService.FollowAsync(userId.Value, request, cancellationToken));
            })
            .RequireAuthorization(Permissions.SocialWrite)
            .WithName("FollowSocialAccount")
            .WithSummary("Sigue a otro miembro o a un personaje IA.");

        social.MapDelete("/follows/{targetType}/{targetId:guid}", async (
                string targetType,
                Guid targetId,
                ClaimsPrincipal principal,
                SocialService socialService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                return ToResult(await socialService.UnfollowAsync(userId.Value, targetType, targetId, cancellationToken));
            })
            .RequireAuthorization(Permissions.SocialWrite)
            .WithName("UnfollowSocialAccount")
            .WithSummary("Deja de seguir a un miembro o personaje IA.");

        return endpoints;
    }

    private static IResult ToResult<T>(SocialResult<T> result) =>
        result.Status switch
        {
            SocialResultStatus.Ok => Results.Ok(result.Value),
            SocialResultStatus.Invalid => Results.ValidationProblem(
                result.Errors.ToDictionary(pair => pair.Key, pair => pair.Value),
                title: "Datos no válidos"),
            SocialResultStatus.NotFound => Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "No encontrado",
                detail: result.Message),
            SocialResultStatus.Forbidden => Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Acción no permitida",
                detail: result.Message),
            _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError),
        };

    private static Guid? GetUserId(ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : null;
    }
}
