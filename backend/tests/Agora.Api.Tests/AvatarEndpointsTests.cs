using System.Net;
using System.Net.Http.Json;
using Agora.Modules.Avatar.Application.Contracts;
using Agora.Modules.Identity.Application.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Agora.Api.Tests;

public sealed class AvatarEndpointsTests
{
    private static readonly Guid BodyRound = Guid.Parse("11111111-1111-1111-1111-111111111101");
    private static readonly Guid BodyTall = Guid.Parse("11111111-1111-1111-1111-111111111102");
    private static readonly Guid FaceSmile = Guid.Parse("22222222-2222-2222-2222-222222222201");
    private static readonly Guid FaceWink = Guid.Parse("22222222-2222-2222-2222-222222222202");
    private static readonly Guid OutfitExplorer = Guid.Parse("33333333-3333-3333-3333-333333333301");
    private static readonly Guid OutfitCreator = Guid.Parse("33333333-3333-3333-3333-333333333303");
    private static readonly Guid HatCap = Guid.Parse("44444444-4444-4444-4444-444444444401");
    private static readonly Guid HatCrown = Guid.Parse("44444444-4444-4444-4444-444444444403");
    private static readonly Guid AccessoryGlasses = Guid.Parse("55555555-5555-5555-5555-555555555501");
    private static readonly Guid BackpackSatchel = Guid.Parse("66666666-6666-6666-6666-666666666601");
    private static readonly Guid EffectSparkles = Guid.Parse("77777777-7777-7777-7777-777777777701");

    [Fact]
    public async Task AvatarEndpoints_RequireAuthentication()
    {
        using var factory = new AuthApiFactory();
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/avatar/catalog")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/avatar/me")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await client.PutAsJsonAsync("/api/avatar/me", new UpdateAvatarRequest(
                BodyRound, FaceSmile, OutfitExplorer, null, null, null, null,
                "#6C4DF6", "#C8F169", "matte", "idle"))).StatusCode);
    }

    [Fact]
    public async Task GetAvatar_WhenUserIsNew_InitializesStarterInventoryAndDefaultAppearance()
    {
        using var factory = new AuthApiFactory();
        using var client = await CreateAuthenticatedClientAsync(factory, "avatar.new@example.com");

        var catalog = await client.GetFromJsonAsync<AvatarCatalogResponse>("/api/avatar/catalog");
        Assert.NotNull(catalog);
        Assert.True(catalog.Items.Count >= 17);
        Assert.Contains(catalog.Items, item => item.Code == "hat-crown" && !item.IsStarter);
        Assert.Contains("#6C4DF6", catalog.Palette);
        Assert.Contains("glossy", catalog.Materials);
        Assert.Contains("bounce", catalog.Animations);

        var state = await client.GetFromJsonAsync<AvatarStateResponse>("/api/avatar/me");
        Assert.NotNull(state);
        Assert.Equal(BodyRound, state.Avatar.BodyItemId);
        Assert.Equal(FaceSmile, state.Avatar.FaceItemId);
        Assert.Equal(OutfitExplorer, state.Avatar.OutfitItemId);
        Assert.Null(state.Avatar.HatItemId);
        Assert.Equal("#6C4DF6", state.Avatar.BodyColor);
        Assert.Equal("#C8F169", state.Avatar.OutfitColor);
        Assert.Equal("matte", state.Avatar.Material);
        Assert.Equal("idle", state.Avatar.Animation);

        var starterIds = catalog.Items.Where(item => item.IsStarter).Select(item => item.Id).ToHashSet();
        Assert.Equal(starterIds.Count, state.InventoryItemIds.Count);
        Assert.All(state.InventoryItemIds, id => Assert.Contains(id, starterIds));
        Assert.DoesNotContain(HatCrown, state.InventoryItemIds);
    }

    [Fact]
    public async Task UpdateAvatar_WhenValid_PersistsModularComponentsAndAppearance()
    {
        using var factory = new AuthApiFactory();
        using var client = await CreateAuthenticatedClientAsync(factory, "avatar.update@example.com");
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/avatar/me")).StatusCode);

        var update = new UpdateAvatarRequest(
            BodyTall,
            FaceWink,
            OutfitCreator,
            HatCap,
            AccessoryGlasses,
            BackpackSatchel,
            EffectSparkles,
            "#FF8B7B",
            "#8ED8FF",
            "glossy",
            "bounce");

        var response = await client.PutAsJsonAsync("/api/avatar/me", update);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<AvatarResponse>();
        Assert.NotNull(updated);
        Assert.Equal(BodyTall, updated.BodyItemId);
        Assert.Equal(HatCap, updated.HatItemId);
        Assert.Equal("#FF8B7B", updated.BodyColor);
        Assert.Equal("glossy", updated.Material);
        Assert.Equal("bounce", updated.Animation);

        var state = await client.GetFromJsonAsync<AvatarStateResponse>("/api/avatar/me");
        Assert.NotNull(state);
        Assert.Equal(BodyTall, state.Avatar.BodyItemId);
        Assert.Equal(EffectSparkles, state.Avatar.EffectItemId);
        Assert.Equal("#8ED8FF", state.Avatar.OutfitColor);
    }

    [Fact]
    public async Task UpdateAvatar_WhenInvalidOrLocked_ReturnsValidationErrors()
    {
        using var factory = new AuthApiFactory();
        using var client = await CreateAuthenticatedClientAsync(factory, "avatar.invalid@example.com");
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/avatar/me")).StatusCode);

        var invalid = new UpdateAvatarRequest(
            BodyRound,
            null,
            OutfitExplorer,
            BodyTall,
            null,
            null,
            null,
            "#000000",
            "#C8F169",
            "rock",
            "spin");
        var response = await client.PutAsJsonAsync("/api/avatar/me", invalid);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.True(problem.Errors.ContainsKey("faceItemId"));
        Assert.True(problem.Errors.ContainsKey("hatItemId"));
        Assert.True(problem.Errors.ContainsKey("bodyColor"));
        Assert.True(problem.Errors.ContainsKey("material"));
        Assert.True(problem.Errors.ContainsKey("animation"));

        var locked = new UpdateAvatarRequest(
            BodyRound,
            FaceSmile,
            OutfitExplorer,
            HatCrown,
            null,
            null,
            null,
            "#6C4DF6",
            "#C8F169",
            "matte",
            "idle");
        var lockedResponse = await client.PutAsJsonAsync("/api/avatar/me", locked);
        Assert.Equal(HttpStatusCode.BadRequest, lockedResponse.StatusCode);
        var lockedProblem = await lockedResponse.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(lockedProblem);
        Assert.True(lockedProblem.Errors.ContainsKey("hatItemId"));
    }

    private static async Task<HttpClient> CreateAuthenticatedClientAsync(AuthApiFactory factory, string email)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = true,
        });
        var register = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest(email, "Password1", "Persona Avatar"));
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        return client;
    }
}
