using System.Security.Claims;
using Agora.Modules.Identity.Domain;
using Agora.Modules.Knowledge.Application;
using Agora.Modules.Knowledge.Application.Abstractions;
using Agora.Modules.Knowledge.Application.Contracts;
using Agora.Modules.Knowledge.Infrastructure.Persistence;
using Agora.Modules.Knowledge.Infrastructure.Processing;
using Agora.Modules.Knowledge.Infrastructure.Storage;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Pgvector.EntityFrameworkCore;

namespace Agora.Modules.Knowledge.Api;

public static class KnowledgeApiExtensions
{
    public static IServiceCollection AddKnowledgeModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("La cadena de conexión 'ConnectionStrings:Default' es obligatoria.");

        services.Configure<KnowledgeOptions>(configuration.GetSection("Knowledge"));
        services.AddDbContext<KnowledgeDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql => npgsql.UseVector()));
        services.AddScoped<IKnowledgeRepository, KnowledgeRepository>();
        services.AddScoped<KnowledgeService>();
        services.AddScoped<IKnowledgeContextService>(provider => provider.GetRequiredService<KnowledgeService>());
        services.AddScoped<IKnowledgeLessonSource>(provider => provider.GetRequiredService<KnowledgeService>());
        services.Configure<KnowledgeOptions>(configuration.GetSection("Knowledge"));
        services.AddScoped<DocumentProcessor>();
        services.AddSingleton<TextChunker>();
        services.AddSingleton<IEmbeddingProvider, LocalHashingEmbeddingProvider>();
        services.AddSingleton<ITextExtractor, DocumentTextExtractor>();

        var storagePath = configuration["Knowledge:StoragePath"];
        if (string.IsNullOrWhiteSpace(storagePath))
        {
            storagePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Agora",
                "knowledge");
        }

        services.AddSingleton<IDocumentStorage>(new LocalDocumentStorage(storagePath));

        if (configuration.GetValue("Knowledge:ProcessingEnabled", false))
        {
            services.AddHostedService<KnowledgeProcessingWorker>();
        }

        return services;
    }

    public static IEndpointRouteBuilder MapKnowledgeEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var knowledge = endpoints.MapGroup("/api/knowledge").WithTags("Knowledge");

        knowledge.MapPost("/documents", async (
                HttpContext httpContext,
                ClaimsPrincipal principal,
                KnowledgeService knowledgeService,
                CancellationToken cancellationToken) =>
            {
                var ownerId = GetUserId(principal);
                if (ownerId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                if (!httpContext.Request.HasFormContentType)
                {
                    return Results.ValidationProblem(
                        new Dictionary<string, string[]> { ["file"] = ["Debes enviar un archivo en formato multipart/form-data."] },
                        title: "Datos no válidos");
                }

                var form = await httpContext.Request.ReadFormAsync(cancellationToken);
                var file = form.Files.GetFile("file");
                if (file is null)
                {
                    return Results.ValidationProblem(
                        new Dictionary<string, string[]> { ["file"] = ["Debes seleccionar un archivo."] },
                        title: "Datos no válidos");
                }

                await using var stream = file.OpenReadStream();
                var author = principal.FindFirstValue(ClaimTypes.Email)
                    ?? principal.FindFirstValue(ClaimTypes.Name)
                    ?? "unknown";
                var command = new UploadKnowledgeDocumentCommand(
                    ownerId.Value,
                    author,
                    form["title"].ToString(),
                    form["license"].ToString(),
                    file.FileName,
                    file.ContentType,
                    file.Length,
                    stream);

                var result = await knowledgeService.UploadAsync(command, cancellationToken);
                if (!result.Succeeded)
                {
                    return Results.ValidationProblem(
                        result.Errors.ToDictionary(pair => pair.Key, pair => pair.Value),
                        title: "Datos no válidos");
                }

                return Results.Created($"/api/knowledge/documents/{result.Document!.Id}", result.Document);
            })
            .RequireAuthorization(Permissions.KnowledgeUpdate)
            .WithName("UploadKnowledgeDocument")
            .WithSummary("Sube un documento privado y lo encola para procesamiento asíncrono.");

        knowledge.MapGet("/documents", async (
                ClaimsPrincipal principal,
                KnowledgeService knowledgeService,
                CancellationToken cancellationToken) =>
            {
                var ownerId = GetUserId(principal);
                if (ownerId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                return Results.Ok(await knowledgeService.GetDocumentsAsync(ownerId.Value, cancellationToken));
            })
            .RequireAuthorization(Permissions.KnowledgeRead)
            .WithName("GetKnowledgeDocuments")
            .WithSummary("Lista los documentos privados del usuario autenticado.");

        knowledge.MapGet("/documents/{id:guid}", async (
                Guid id,
                ClaimsPrincipal principal,
                KnowledgeService knowledgeService,
                CancellationToken cancellationToken) =>
            {
                var ownerId = GetUserId(principal);
                if (ownerId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                var document = await knowledgeService.GetDocumentAsync(ownerId.Value, id, cancellationToken);
                return document is null
                    ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Documento no encontrado")
                    : Results.Ok(document);
            })
            .RequireAuthorization(Permissions.KnowledgeRead)
            .WithName("GetKnowledgeDocument")
            .WithSummary("Devuelve un documento privado propio.");

        knowledge.MapDelete("/documents/{id:guid}", async (
                Guid id,
                ClaimsPrincipal principal,
                KnowledgeService knowledgeService,
                CancellationToken cancellationToken) =>
            {
                var ownerId = GetUserId(principal);
                if (ownerId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                var deleted = await knowledgeService.DeleteAsync(ownerId.Value, id, cancellationToken);
                return deleted
                    ? Results.NoContent()
                    : Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Documento no encontrado");
            })
            .RequireAuthorization(Permissions.KnowledgeUpdate)
            .WithName("DeleteKnowledgeDocument")
            .WithSummary("Elimina un documento privado propio, sus fragmentos y su archivo almacenado.");

        knowledge.MapPost("/documents/{id:guid}/retry", async (
                Guid id,
                ClaimsPrincipal principal,
                KnowledgeService knowledgeService,
                CancellationToken cancellationToken) =>
            {
                var ownerId = GetUserId(principal);
                if (ownerId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                var result = await knowledgeService.RetryAsync(ownerId.Value, id, cancellationToken);
                return result.Status switch
                {
                    KnowledgeRetryStatus.Ok => Results.Ok(result.Document),
                    KnowledgeRetryStatus.NotFound => Results.Problem(
                        statusCode: StatusCodes.Status404NotFound,
                        title: "Documento no encontrado"),
                    _ => Results.Problem(
                        statusCode: StatusCodes.Status409Conflict,
                        title: "No se puede reintentar",
                        detail: result.Message),
                };
            })
            .RequireAuthorization(Permissions.KnowledgeUpdate)
            .WithName("RetryKnowledgeDocument")
            .WithSummary("Reinicia el procesamiento de un documento privado propio que haya fallado.");

        knowledge.MapPost("/search", async (
                SearchKnowledgeRequest request,
                ClaimsPrincipal principal,
                KnowledgeService knowledgeService,
                CancellationToken cancellationToken) =>
            {
                var ownerId = GetUserId(principal);
                if (ownerId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                var result = await knowledgeService.SearchAsync(ownerId.Value, request, cancellationToken);
                if (!result.Succeeded)
                {
                    return Results.ValidationProblem(
                        result.Errors.ToDictionary(pair => pair.Key, pair => pair.Value),
                        title: "Datos no válidos");
                }

                return Results.Ok(result.Response);
            })
            .RequireAuthorization(Permissions.KnowledgeRead)
            .WithName("SearchKnowledge")
            .WithSummary("Busca semánticamente en los fragmentos de documentos propios.");

        return endpoints;
    }

    private static Guid? GetUserId(ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : null;
    }
}
