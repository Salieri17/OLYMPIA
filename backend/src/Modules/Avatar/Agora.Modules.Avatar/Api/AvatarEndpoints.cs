using System.Security.Claims;
using Agora.Modules.Avatar.Application;
using Agora.Modules.Avatar.Application.Abstractions;
using Agora.Modules.Avatar.Application.Contracts;
using Agora.Modules.Avatar.Infrastructure.Persistence;
using Agora.Modules.Identity.Domain;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Agora.Modules.Avatar.Api;

public static class AvatarApiExtensions
{
    public static IServiceCollection AddAvatarModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("La cadena de conexión 'ConnectionStrings:Default' es obligatoria.");

        services.AddDbContext<AvatarDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IAvatarRepository, AvatarRepository>();
        services.AddScoped<AvatarService>();

        return services;
    }

    public static IEndpointRouteBuilder MapAvatarEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var avatar = endpoints.MapGroup("/api/avatar").WithTags("Avatar");

        avatar.MapGet("/catalog", async (AvatarService avatarService, CancellationToken cancellationToken) =>
                Results.Ok(await avatarService.GetCatalogAsync(cancellationToken)))
            .RequireAuthorization(Permissions.AvatarRead)
            .WithName("GetAvatarCatalog")
            .WithSummary("Devuelve el catálogo modular y las opciones de personalización del avatar.");

        avatar.MapGet("/me", async (
                ClaimsPrincipal principal,
                AvatarService avatarService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                return Results.Ok(await avatarService.GetStateAsync(userId.Value, cancellationToken));
            })
            .RequireAuthorization(Permissions.AvatarRead)
            .WithName("GetMyAvatar")
            .WithSummary("Devuelve el avatar, apariencia e inventario del usuario autenticado.");

        avatar.MapPut("/me", async (
                UpdateAvatarRequest request,
                ClaimsPrincipal principal,
                AvatarService avatarService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                var result = await avatarService.UpdateAsync(userId.Value, request, cancellationToken);
                if (!result.Succeeded)
                {
                    return Results.ValidationProblem(
                        result.Errors.ToDictionary(pair => pair.Key, pair => pair.Value),
                        title: "Datos no válidos");
                }

                return Results.Ok(result.Avatar);
            })
            .RequireAuthorization(Permissions.AvatarUpdate)
            .WithName("UpdateMyAvatar")
            .WithSummary("Actualiza los componentes, colores, material y animación del avatar.");

        return endpoints;
    }

    private static Guid? GetUserId(ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : null;
    }
}
