using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.MobileGateway.Clients;
using Xunit;

namespace MelodiasMario.InternalHttp.IntegrationTests;

public sealed class InternalAuthorizationTests
{
    private static readonly byte[] GatewayKey = Enumerable.Range(1, 32).Select(x => (byte)x).ToArray();
    private static readonly byte[] PlaybackKey = Enumerable.Range(33, 32).Select(x => (byte)x).ToArray();

    [Theory]
    [InlineData("playback")]
    [InlineData("playlists")]
    [InlineData("discovery")]
    [InlineData("identity")]
    public async Task EachOwnerRejectsUnsignedWrongAudienceExpiredAndForgedActorRequests(string owner)
    {
        await using var app = await StartAsync(owner);
        using var client = app.GetTestClient();
        var path = "/internal/v1/probe/guilds/123";
        var token = InternalTokenIssuer.Create("mobile-gateway", owner, GatewayKey, new InternalActor(42, 123));
        Assert.Equal(HttpStatusCode.NoContent, await SendAsync(client, path, token));
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(client, path, null));
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(client, path,
            InternalTokenIssuer.Create("mobile-gateway", "wrong-audience", GatewayKey, new InternalActor(42, 123))));
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(client, path,
            InternalTokenIssuer.Create("unknown-caller", owner, GatewayKey, new InternalActor(42, 123))));
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(client, path,
            CreateExpiredToken(owner)));
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(client, path,
            InternalTokenIssuer.Create("mobile-gateway", owner, PlaybackKey, new InternalActor(42, 123))));
        // The extra headers in SendAsync claim guild 123; only signed claims may authorize the probe.
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(client, path,
            InternalTokenIssuer.Create("mobile-gateway", owner, GatewayKey, new InternalActor(42, 456))));
        Assert.Equal(HttpStatusCode.Forbidden, await SendAsync(client, path,
            InternalTokenIssuer.Create("mobile-gateway", owner, GatewayKey)));
        Assert.Equal(HttpStatusCode.NoContent, await SendAsync(client, "/internal/v1/probe",
            InternalTokenIssuer.Create("mobile-gateway", owner, GatewayKey)));
    }

    [Fact]
    public async Task TypedGatewayClientAuthenticatesAgainstRealPlaybackRegistration()
    {
        await using var app = await StartAsync("playback");
        using var http = app.GetTestClient();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["InternalClients:AllowInsecureHttp"] = "true",
            ["InternalClients:playback:BaseAddress"] = http.BaseAddress!.AbsoluteUri,
            ["InternalClients:playback:Key"] = Convert.ToBase64String(GatewayKey)
        }).Build();
        var settings = InternalClientSettings.Read(config, "mobile-gateway", "playback");
        var client = new PlaybackServiceClient(http, settings);
        Assert.Equal(InternalCallStatus.Success, await client.ProbeAsync());
        Assert.Equal(InternalCallStatus.Success, await client.ProbeGuildAsync(new InternalActor(42, 123)));
    }

    [Fact]
    public async Task LongLivedAndPartiallyDelegatedTokensAreRejected()
    {
        await using var app = await StartAsync("playback");
        using var client = app.GetTestClient();
        var now = DateTimeOffset.UtcNow;
        var issued = new Claim(JwtRegisteredClaimNames.Iat, now.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture), ClaimValueTypes.Integer64);
        string Token(int lifetime, params Claim[] claims) => new JwtSecurityTokenHandler().WriteToken(
            new JwtSecurityToken("mobile-gateway", "playback", claims.Prepend(issued),
                now.UtcDateTime, now.AddSeconds(lifetime).UtcDateTime,
                new SigningCredentials(new SymmetricSecurityKey(GatewayKey), SecurityAlgorithms.HmacSha256)));
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(client, "/internal/v1/probe", Token(600)));
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(client, "/internal/v1/probe",
            Token(60, new Claim("actor_id", "42"))));
    }

    [Fact]
    public async Task ConfiguredCallerCannotImpersonateAnotherCaller()
    {
        await using var app = await StartAsync("identity", allowPlayback: true);
        using var client = app.GetTestClient();
        var path = "/internal/v1/probe";
        Assert.Equal(HttpStatusCode.NoContent, await SendAsync(client, path,
            InternalTokenIssuer.Create("playback", "identity", PlaybackKey)));
        Assert.Equal(HttpStatusCode.Unauthorized, await SendAsync(client, path,
            InternalTokenIssuer.Create("playback", "identity", GatewayKey)));
    }

    [Fact]
    public async Task DisabledAuthenticationDoesNotExposeProbe()
    {
        await using var app = await StartAsync("playback", enabled: false);
        using var client = app.GetTestClient();
        Assert.Equal(HttpStatusCode.NotFound, await SendAsync(client, "/internal/v1/probe", null));
    }

    [Fact]
    public void UnknownCallerConfigurationFailsClosed()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["InternalAuth:Enabled"] = "true",
            ["InternalAuth:Callers:playlists"] = Convert.ToBase64String(GatewayKey)
        });
        Assert.Throws<InvalidOperationException>(() =>
            MelodiasMario.Playback.Host.Security.InternalRequestAuthentication.Register(builder.Services, builder.Configuration));
    }

    private static async Task<WebApplication> StartAsync(string owner, bool allowPlayback = false, bool enabled = true)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        var settings = new Dictionary<string, string?>
        {
            ["InternalAuth:Enabled"] = enabled.ToString(),
            ["InternalAuth:Callers:mobile-gateway"] = Convert.ToBase64String(GatewayKey)
        };
        if (allowPlayback)
            settings["InternalAuth:Callers:playback"] = Convert.ToBase64String(PlaybackKey);
        builder.Configuration.AddInMemoryCollection(settings);

        var registered = owner switch
        {
            "playback" => MelodiasMario.Playback.Host.Security.InternalRequestAuthentication.Register(builder.Services, builder.Configuration),
            "playlists" => MelodiasMario.Playlists.Api.Security.InternalRequestAuthentication.Register(builder.Services, builder.Configuration),
            "discovery" => MelodiasMario.Discovery.Api.Security.InternalRequestAuthentication.Register(builder.Services, builder.Configuration),
            "identity" => MelodiasMario.Identity.Api.Security.InternalRequestAuthentication.Register(builder.Services, builder.Configuration),
            _ => throw new ArgumentOutOfRangeException(nameof(owner))
        };

        var app = builder.Build();
        if (registered)
        {
            switch (owner)
            {
                case "playback": MelodiasMario.Playback.Host.Security.InternalRequestAuthentication.Map(app); break;
                case "playlists": MelodiasMario.Playlists.Api.Security.InternalRequestAuthentication.Map(app); break;
                case "discovery": MelodiasMario.Discovery.Api.Security.InternalRequestAuthentication.Map(app); break;
                case "identity": MelodiasMario.Identity.Api.Security.InternalRequestAuthentication.Map(app); break;
            }
        }
        await app.StartAsync();
        return app;
    }

    private static async Task<HttpStatusCode> SendAsync(HttpClient client, string path, string? token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("X-Actor-Id", "42");
        request.Headers.Add("X-Guild-Id", "123");
        request.Headers.Add("X-Correlation-Id", "invalid-correlation");
        using var response = await client.SendAsync(request);
        if (response.StatusCode != HttpStatusCode.NotFound)
            Assert.True(Guid.TryParseExact(response.Headers.GetValues("X-Correlation-Id").Single(), "N", out _));
        return response.StatusCode;
    }

    private static string CreateExpiredToken(string owner)
    {
        var issued = DateTimeOffset.UtcNow.AddMinutes(-3);
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken("mobile-gateway", owner,
            new[] { new Claim(JwtRegisteredClaimNames.Iat, issued.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture), ClaimValueTypes.Integer64) },
            issued.UtcDateTime, issued.AddSeconds(60).UtcDateTime,
            new SigningCredentials(new SymmetricSecurityKey(GatewayKey), SecurityAlgorithms.HmacSha256)));
    }
}
