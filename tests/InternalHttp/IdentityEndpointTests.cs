using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using MelodiasMario.Identity.Api;
using MelodiasMario.Identity.Api.Security;
using MelodiasMario.Identity.Contracts;
using MelodiasMario.Identity.Core.Guilds;
using MelodiasMario.Identity.Core.Guilds.Models;
using MelodiasMario.Identity.Core.Users;
using MelodiasMario.InternalHttp.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MelodiasMario.InternalHttp.IntegrationTests;

public sealed class IdentityEndpointTests
{
    private static readonly byte[] GatewayKey = RandomNumberGenerator.GetBytes(32);
    private static readonly byte[] PlaybackKey = RandomNumberGenerator.GetBytes(32);

    [Theory]
    [InlineData(42, 123, GuildAccessStatus.Allowed)]
    [InlineData(42, 456, GuildAccessStatus.PremiumRequired)]
    [InlineData(43, 123, GuildAccessStatus.Forbidden)]
    public async Task GuildAccess_UsesSignedScopeAndChecksMembershipAndPremium(
        int userId,
        int guildId,
        GuildAccessStatus expected)
    {
        await using var app = await StartAsync();
        using var client = app.GetTestClient();
        var actor = new InternalActor((ulong)userId, (ulong)guildId);
        var token = InternalTokenIssuer.Create("mobile-gateway", "identity", GatewayKey, actor);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        client.DefaultRequestHeaders.Add("X-Actor-Id", "42");
        client.DefaultRequestHeaders.Add("X-Guild-Id", "123");

        using var response = await client.PostAsync("/internal/v1/identity/guilds/access", null);
        var reply = await response.Content.ReadFromJsonAsync<IdentityReply<GuildAccessStatus>>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(expected, reply!.Value);
        Assert.True(response.Headers.CacheControl!.NoStore);
    }

    [Theory]
    [InlineData("missing", "auth/start", HttpStatusCode.Unauthorized)]
    [InlineData("playback", "auth/start", HttpStatusCode.Forbidden)]
    [InlineData("service", "guilds", HttpStatusCode.Forbidden)]
    [InlineData("user", "guilds/access", HttpStatusCode.Forbidden)]
    [InlineData("guild", "guilds", HttpStatusCode.Forbidden)]
    [InlineData("user", "auth/start", HttpStatusCode.Forbidden)]
    [InlineData("user", "guilds", HttpStatusCode.OK)]
    [InlineData("service", "auth/start", HttpStatusCode.OK)]
    public async Task OwnerRoutes_EnforceCallerAndDelegation(string scope, string path, HttpStatusCode expected)
    {
        await using var app = await StartAsync();
        using var client = app.GetTestClient();
        var token = scope switch
        {
            "missing" => null,
            "playback" => InternalTokenIssuer.Create("playback", "identity", PlaybackKey),
            "user" => InternalTokenIssuer.Create("mobile-gateway", "identity", GatewayKey, subject: 42),
            "guild" => InternalTokenIssuer.Create("mobile-gateway", "identity", GatewayKey, new InternalActor(42, 123)),
            _ => InternalTokenIssuer.Create("mobile-gateway", "identity", GatewayKey)
        };

        if (token is not null)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        using var response = await client.PostAsync("/internal/v1/identity/" + path, null);

        Assert.Equal(expected, response.StatusCode);
    }

    [Theory]
    [InlineData("gateway", 2, HttpStatusCode.OK)]
    [InlineData("gateway", 0, HttpStatusCode.BadRequest)]
    [InlineData("gateway", 201, HttpStatusCode.BadRequest)]
    [InlineData("playback", 1, HttpStatusCode.Forbidden)]
    [InlineData("user", 1, HttpStatusCode.Forbidden)]
    public async Task RequesterNamesAcceptOnlyBoundedGatewayServiceRequests(
        string scope, int count, HttpStatusCode expected)
    {
        await using var app = await StartAsync();
        using var client = app.GetTestClient();
        var token = scope switch
        {
            "playback" => InternalTokenIssuer.Create("playback", "identity", PlaybackKey),
            "user" => InternalTokenIssuer.Create("mobile-gateway", "identity", GatewayKey, subject: 42),
            _ => InternalTokenIssuer.Create("mobile-gateway", "identity", GatewayKey)
        };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var request = new RequesterNamesRequest(Enumerable.Repeat(42UL, count).ToArray());
        using var response = await client.PostAsJsonAsync("/internal/v1/identity/requester-names", request);
        Assert.Equal(expected, response.StatusCode);
        if (expected == HttpStatusCode.OK)
        {
            var reply = await response.Content.ReadFromJsonAsync<IdentityReply<IReadOnlyDictionary<ulong, string>>>();
            Assert.Equal("Name", reply!.Value[42]);
        }
    }

    private static async Task<WebApplication> StartAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["InternalAuth:Enabled"] = "true",
            ["InternalAuth:Callers:mobile-gateway"] = Convert.ToBase64String(GatewayKey),
            ["InternalAuth:Callers:playback"] = Convert.ToBase64String(PlaybackKey),
            ["ConnectionStrings:Identity"] = "Host=localhost;Database=identity_db;Username=identity_runtime",
            ["AppAuth:SigningKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
            ["AppAuth:Issuer"] = "test",
            ["AppAuth:Audience"] = "mobile",
            ["DiscordOAuth:ClientId"] = "fixture",
            ["DiscordOAuth:ClientSecret"] = "fixture",
            ["DiscordOAuth:RedirectUri"] = "https://example.invalid/callback"
        });

        InternalRequestAuthentication.Register(builder.Services, builder.Configuration);
        builder.Services.AddIdentityOwner(builder.Configuration);
        builder.Services.AddSingleton<IGuildAccessRepository, FixtureGuildAccessRepository>();
        builder.Services.AddSingleton<IRequesterNameReader, FixtureRequesterNames>();
        var app = builder.Build();
        InternalRequestAuthentication.Map(app);
        app.MapIdentityEndpoints();
        await app.StartAsync();

        return app;
    }
}
