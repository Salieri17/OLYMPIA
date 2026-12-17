using System.Net;
using System.Net.Http.Json;
using Agora.Modules.Identity.Application.Contracts;
using Agora.Modules.Identity.Domain;
using Agora.Modules.Identity.Infrastructure.Persistence;
using Agora.Modules.Profiles.Application.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Agora.Api.Tests;

public sealed class AuthEndpointsTests
{
    [Fact]
    public async Task Register_WhenValid_CreatesAccountSessionAndProfile()
    {
        using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true,
        });

        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("Ana@Example.com", "Password1", "Ana"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<AuthUserResponse>();
        Assert.NotNull(payload);
        Assert.Equal("ana@example.com", payload.Email);
        Assert.Equal("Ana", payload.DisplayName);
        Assert.Contains(Roles.Member, payload.Roles);
        Assert.Contains(Permissions.ProfileRead, payload.Permissions);
        Assert.True(response.Headers.TryGetValues("Set-Cookie", out var cookies));
        var cookie = Assert.Single(cookies);
        Assert.Contains("agora.auth=", cookie);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);

        var me = await client.GetFromJsonAsync<AuthUserResponse>("/api/auth/me");
        Assert.NotNull(me);
        Assert.Equal(payload.Id, me.Id);

        var profile = await client.GetFromJsonAsync<ProfileResponse>("/api/profiles/me");
        Assert.NotNull(profile);
        Assert.Equal("Ana", profile.DisplayName);

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var stored = await dbContext.Users.SingleAsync(user => user.Email == "ana@example.com");
        Assert.NotEqual("Password1", stored.PasswordHash);
        Assert.False(string.IsNullOrWhiteSpace(stored.PasswordHash));
    }

    [Fact]
    public async Task Register_WhenEmailAlreadyExists_ReturnsConflict()
    {
        using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();
        var first = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("ana@example.com", "Password1", "Ana"));
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        using var anonymousClient = factory.CreateClient();
        var second = await anonymousClient.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("ANA@example.com", "Password1", "Otra Ana"));

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        var problem = await second.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.True(problem.Errors.ContainsKey("email"));
    }

    [Fact]
    public async Task Register_WhenDataIsInvalid_ReturnsValidationProblem()
    {
        using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("not-an-email", "short", "A"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.True(problem.Errors.ContainsKey("email"));
        Assert.True(problem.Errors.ContainsKey("password"));
        Assert.True(problem.Errors.ContainsKey("displayName"));
    }

    [Fact]
    public async Task Login_AndLogout_ManageSessionLifecycle()
    {
        using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true,
        });
        var register = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("luis@example.com", "Password1", "Luis"));
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync("/api/auth/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);

        var invalidLogin = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("luis@example.com", "WrongPassword1"));
        Assert.Equal(HttpStatusCode.Unauthorized, invalidLogin.StatusCode);
        var problem = await invalidLogin.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("No autorizado", problem.Title);

        var validLogin = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("luis@example.com", "Password1"));
        Assert.Equal(HttpStatusCode.OK, validLogin.StatusCode);
        var me = await client.GetFromJsonAsync<AuthUserResponse>("/api/auth/me");
        Assert.NotNull(me);
        Assert.Equal("Luis", me.DisplayName);

        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync("/api/auth/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Profile_RequiresAuthentication_ValidatesAndUpdates()
    {
        using var factory = new AuthApiFactory();
        using var anonymousClient = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymousClient.GetAsync("/api/profiles/me")).StatusCode);

        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true,
        });
        var register = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("marta@example.com", "Password1", "Marta"));
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var invalid = await client.PutAsJsonAsync(
            "/api/profiles/me",
            new UpdateProfileRequest("M", new string('x', 281)));
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        var problem = await invalid.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.True(problem.Errors.ContainsKey("displayName"));
        Assert.True(problem.Errors.ContainsKey("bio"));

        var update = await client.PutAsJsonAsync(
            "/api/profiles/me",
            new UpdateProfileRequest("Marta R.", "Aprendiendo en Agora."));
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var updated = await update.Content.ReadFromJsonAsync<ProfileResponse>();
        Assert.NotNull(updated);
        Assert.Equal("Marta R.", updated.DisplayName);
        Assert.Equal("Aprendiendo en Agora.", updated.Bio);

        var me = await client.GetFromJsonAsync<AuthUserResponse>("/api/auth/me");
        Assert.NotNull(me);
        Assert.Equal("Marta R.", me.DisplayName);
    }

    [Fact]
    public async Task AdminUsers_RequiresAdminPermission()
    {
        using var factory = new AuthApiFactory();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true,
        });
        var register = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("admin@example.com", "Password1", "Admin"));
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        var registeredUser = await register.Content.ReadFromJsonAsync<AuthUserResponse>();
        Assert.NotNull(registeredUser);

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/admin/users")).StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            var user = await dbContext.Users.SingleAsync(item => item.Id == registeredUser.Id);
            var adminRole = await dbContext.Roles.SingleAsync(role => role.Name == Roles.Admin);
            user.AssignRole(adminRole.Id);
            await dbContext.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync("/api/auth/logout", null)).StatusCode);
        var login = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("admin@example.com", "Password1"));
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var users = await client.GetFromJsonAsync<IReadOnlyList<AdminUserResponse>>("/api/admin/users");
        Assert.NotNull(users);
        Assert.Contains(users, user => user.Email == "admin@example.com" && user.Roles.Contains(Roles.Admin));
    }

    [Fact]
    public async Task AuthEndpoints_WhenRateLimitExceeded_ReturnTooManyRequests()
    {
        using var factory = new AuthApiFactory(authPermitLimit: 2);
        using var client = factory.CreateClient();

        var first = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("nobody@example.com", "Password1"));
        var second = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("nobody@example.com", "Password1"));
        var third = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest("nobody@example.com", "Password1"));

        Assert.Equal(HttpStatusCode.Unauthorized, first.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, second.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
    }
}
