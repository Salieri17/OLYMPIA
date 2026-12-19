using System.Security.Claims;
using System.Threading.RateLimiting;
using Agora.Modules.Identity.Application;
using Agora.Modules.Identity.Application.Abstractions;
using Agora.Modules.Identity.Application.Common;
using Agora.Modules.Identity.Application.Contracts;
using Agora.Modules.Identity.Domain;
using Agora.Modules.Identity.Infrastructure.Persistence;
using Agora.Modules.Identity.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Agora.Modules.Identity.Api;

public static class IdentityApiExtensions
{
    public const string AuthRateLimitPolicy = "auth";

    public static IServiceCollection AddIdentityModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("La cadena de conexión 'ConnectionStrings:Default' es obligatoria.");

        services.AddDbContext<IdentityDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddSingleton<IPasswordHasher, PasswordHasherAdapter>();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<AuthService>();

        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = "agora.auth";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.ExpireTimeSpan = TimeSpan.FromDays(7);
                options.SlidingExpiration = true;
                options.Events = new CookieAuthenticationEvents
                {
                    OnRedirectToLogin = context => WriteProblemAsync(
                        context.HttpContext,
                        StatusCodes.Status401Unauthorized,
                        "No autenticado",
                        "Debes iniciar sesión para acceder a este recurso."),
                    OnRedirectToAccessDenied = context => WriteProblemAsync(
                        context.HttpContext,
                        StatusCodes.Status403Forbidden,
                        "Acceso denegado",
                        "No tienes permisos para realizar esta acción."),
                };
            });

        services.AddAuthorization(options =>
        {
            options.AddPolicy(Permissions.ProfileRead, policy =>
                policy.RequireAuthenticatedUser().RequireClaim(Permissions.ClaimType, Permissions.ProfileRead));
            options.AddPolicy(Permissions.ProfileUpdate, policy =>
                policy.RequireAuthenticatedUser().RequireClaim(Permissions.ClaimType, Permissions.ProfileUpdate));
            options.AddPolicy(Permissions.AvatarRead, policy =>
                policy.RequireAuthenticatedUser().RequireClaim(Permissions.ClaimType, Permissions.AvatarRead));
            options.AddPolicy(Permissions.AvatarUpdate, policy =>
                policy.RequireAuthenticatedUser().RequireClaim(Permissions.ClaimType, Permissions.AvatarUpdate));
            options.AddPolicy(Permissions.KnowledgeRead, policy =>
                policy.RequireAuthenticatedUser().RequireClaim(Permissions.ClaimType, Permissions.KnowledgeRead));
            options.AddPolicy(Permissions.KnowledgeUpdate, policy =>
                policy.RequireAuthenticatedUser().RequireClaim(Permissions.ClaimType, Permissions.KnowledgeUpdate));
            options.AddPolicy(Permissions.AiRead, policy =>
                policy.RequireAuthenticatedUser().RequireClaim(Permissions.ClaimType, Permissions.AiRead));
            options.AddPolicy(Permissions.AiUse, policy =>
                policy.RequireAuthenticatedUser().RequireClaim(Permissions.ClaimType, Permissions.AiUse));
            options.AddPolicy(Permissions.SocialRead, policy =>
                policy.RequireAuthenticatedUser().RequireClaim(Permissions.ClaimType, Permissions.SocialRead));
            options.AddPolicy(Permissions.SocialWrite, policy =>
                policy.RequireAuthenticatedUser().RequireClaim(Permissions.ClaimType, Permissions.SocialWrite));
            options.AddPolicy(Permissions.AdminUsersRead, policy =>
                policy.RequireAuthenticatedUser().RequireClaim(Permissions.ClaimType, Permissions.AdminUsersRead));
        });

        var authPermitLimit = configuration.GetValue("RateLimiting:AuthPermitLimit", 20);
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(AuthRateLimitPolicy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = authPermitLimit,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                    }));
            options.OnRejected = async (context, cancellationToken) =>
            {
                await WriteProblemAsync(
                    context.HttpContext,
                    StatusCodes.Status429TooManyRequests,
                    "Demasiadas peticiones",
                    "Has realizado demasiados intentos. Espera un momento antes de volver a intentarlo.");
            };
        });

        return services;
    }

    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var auth = endpoints.MapGroup("/api/auth").WithTags("Identity");

        auth.MapPost("/register", async (
                RegisterRequest request,
                HttpContext httpContext,
                AuthService authService,
                CancellationToken cancellationToken) =>
            {
                var result = await authService.RegisterAsync(request, cancellationToken);
                if (!result.Succeeded)
                {
                    return ToProblemResult(result);
                }

                await SignInAsync(httpContext, result.Value!);
                return Results.Created("/api/auth/me", result.Value);
            })
            .AllowAnonymous()
            .RequireRateLimiting(AuthRateLimitPolicy)
            .WithName("Register")
            .WithSummary("Crea una cuenta de usuario y abre una sesión.");

        auth.MapPost("/login", async (
                LoginRequest request,
                HttpContext httpContext,
                AuthService authService,
                CancellationToken cancellationToken) =>
            {
                var result = await authService.LoginAsync(request, cancellationToken);
                if (!result.Succeeded)
                {
                    return ToProblemResult(result);
                }

                await SignInAsync(httpContext, result.Value!);
                return Results.Ok(result.Value);
            })
            .AllowAnonymous()
            .RequireRateLimiting(AuthRateLimitPolicy)
            .WithName("Login")
            .WithSummary("Inicia sesión con correo electrónico y contraseña.");

        auth.MapGet("/me", async (
                ClaimsPrincipal principal,
                AuthService authService,
                CancellationToken cancellationToken) =>
            {
                var userId = GetUserId(principal);
                if (userId is null)
                {
                    return UnauthorizedProblem();
                }

                var user = await authService.GetCurrentAsync(userId.Value, cancellationToken);
                return user is null ? UnauthorizedProblem() : Results.Ok(user);
            })
            .RequireAuthorization()
            .WithName("GetCurrentUser")
            .WithSummary("Devuelve la sesión y los permisos del usuario actual.");

        auth.MapPost("/logout", async (HttpContext httpContext) =>
            {
                await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return Results.NoContent();
            })
            .AllowAnonymous()
            .WithName("Logout")
            .WithSummary("Cierra la sesión actual.");

        var admin = endpoints.MapGroup("/api/admin")
            .WithTags("Admin")
            .RequireAuthorization(Permissions.AdminUsersRead);
        admin.MapGet("/users", async (AuthService authService, CancellationToken cancellationToken) =>
                Results.Ok(await authService.GetUsersAsync(cancellationToken)))
            .WithName("GetAdminUsers")
            .WithSummary("Lista las cuentas registradas (solo administración).");

        return endpoints;
    }

    private static async Task SignInAsync(HttpContext httpContext, AuthUserResponse user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Email),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.GivenName, user.DisplayName),
        };
        claims.AddRange(user.Roles.Select(role => new Claim(ClaimTypes.Role, role)));
        claims.AddRange(user.Permissions.Select(permission => new Claim(Permissions.ClaimType, permission)));

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await httpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = true });
    }

    private static Guid? GetUserId(ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : null;
    }

    private static IResult ToProblemResult<T>(OperationResult<T> result) =>
        result.Status switch
        {
            OperationStatus.Invalid => Results.ValidationProblem(
                result.Errors.ToDictionary(pair => pair.Key, pair => pair.Value),
                title: "Datos no válidos"),
            OperationStatus.Conflict => Results.ValidationProblem(
                result.Errors.ToDictionary(pair => pair.Key, pair => pair.Value),
                statusCode: StatusCodes.Status409Conflict,
                title: "Conflicto",
                detail: result.Message),
            OperationStatus.Unauthorized => Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "No autorizado",
                detail: result.Message),
            _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError),
        };

    private static IResult UnauthorizedProblem() =>
        Results.Problem(
            statusCode: StatusCodes.Status401Unauthorized,
            title: "No autenticado",
            detail: "La sesión no es válida o ha caducado.");

    private static Task WriteProblemAsync(HttpContext httpContext, int statusCode, string title, string detail)
    {
        httpContext.Response.StatusCode = statusCode;
        httpContext.Response.ContentType = "application/problem+json; charset=utf-8";
        return httpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
        });
    }
}
