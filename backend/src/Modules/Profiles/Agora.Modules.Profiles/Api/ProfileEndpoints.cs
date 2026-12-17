using System.Security.Claims;
using Agora.Modules.Identity.Application.Abstractions;
using Agora.Modules.Identity.Domain;
using Agora.Modules.Profiles.Application;
using Agora.Modules.Profiles.Application.Abstractions;
using Agora.Modules.Profiles.Application.Contracts;
using Agora.Modules.Profiles.Infrastructure.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Agora.Modules.Profiles.Api;

public static class ProfileApiExtensions
{
    public static IServiceCollection AddProfilesModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("La cadena de conexión 'ConnectionStrings:Default' es obligatoria.");

        services.AddDbContext<ProfilesDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IProfileRepository, ProfileRepository>();
        services.AddScoped<IProfileGateway, ProfileGatewayAdapter>();
        services.AddScoped<ProfileService>();

        return services;
    }

    public static IEndpointRouteBuilder MapProfileEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var profiles = endpoints.MapGroup("/api/profiles").WithTags("Profiles");

        profiles.MapGet("/me", async (
                ClaimsPrincipal principal,
                ProfileService profileService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                var profile = await profileService.GetAsync(userId.Value, cancellationToken);
                return profile is null
                    ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Perfil no encontrado")
                    : Results.Ok(profile);
            })
            .RequireAuthorization(Permissions.ProfileRead)
            .WithName("GetMyProfile")
            .WithSummary("Devuelve el perfil del usuario autenticado.");

        profiles.MapPut("/me", async (
                UpdateProfileRequest request,
                ClaimsPrincipal principal,
                ProfileService profileService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado");
                }

                var result = await profileService.UpdateAsync(userId.Value, request, cancellationToken);
                if (!result.Succeeded)
                {
                    if (result.Errors.Count > 0)
                    {
                        return Results.ValidationProblem(
                            result.Errors.ToDictionary(pair => pair.Key, pair => pair.Value),
                            title: "Datos no válidos");
                    }

                    return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Perfil no encontrado");
                }

                return Results.Ok(result.Profile);
            })
            .RequireAuthorization(Permissions.ProfileUpdate)
            .WithName("UpdateMyProfile")
            .WithSummary("Actualiza el nombre visible y la biografía del usuario autenticado.");

        return endpoints;
    }

    private static Guid? GetUserId(ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : null;
    }
}
