using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using MelodiasMario.InternalHttp.Clients;
using MelodiasMario.InternalHttp.Security;
using MelodiasMario.MobileGateway.Clients;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Xunit;
using DiscoveryAuthentication = MelodiasMario.Discovery.Api.Security.InternalRequestAuthentication;
using IdentityAuthentication = MelodiasMario.Identity.Api.Security.InternalRequestAuthentication;
using PlaybackAuthentication = MelodiasMario.Playback.Host.Security.InternalRequestAuthentication;
using PlaylistsAuthentication = MelodiasMario.Playlists.Api.Security.InternalRequestAuthentication;

namespace MelodiasMario.InternalHttp.IntegrationTests;

public sealed class InternalAuthorizationTests
{
    private const string GatewayCaller = "mobile-gateway";
    private const string ProbePath = "/internal/v1/probe";
    private const string GuildProbePath = "/internal/v1/probe/guilds/123";

    private static readonly byte[] GatewayKey = Enumerable.Range(1, 32).Select(value => (byte)value).ToArray();
    private static readonly byte[] PlaybackKey = Enumerable.Range(33, 32).Select(value => (byte)value).ToArray();

    [Theory]
    [InlineData("playback")]
    [InlineData("playlists")]
    [InlineData("discovery")]
    [InlineData("identity")]
    public async Task ValidDelegation_ReturnsNoContent(string owner)
    {
        await using var app = await StartAsync(owner);
        using var client = app.GetTestClient();
        var actor = new InternalActor(42, 123);
        var token = InternalTokenIssuer.Create(GatewayCaller, owner, GatewayKey, actor);

        var status = await SendAsync(client, GuildProbePath, token);

        Assert.Equal(HttpStatusCode.NoContent, status);
    }

    [Theory]
    [InlineData("playback")]
    [InlineData("playlists")]
    [InlineData("discovery")]
    [InlineData("identity")]
    public async Task ValidServiceTokenWithoutDelegation_ReturnsNoContentForGeneralProbe(string owner)
    {
        await using var app = await StartAsync(owner);
        using var client = app.GetTestClient();
        var token = InternalTokenIssuer.Create(GatewayCaller, owner, GatewayKey);

        var status = await SendAsync(client, ProbePath, token);

        Assert.Equal(HttpStatusCode.NoContent, status);
    }

    public static IEnumerable<object[]> InvalidCredentials()
    {
        var owners = new[] { "playback", "playlists", "discovery", "identity" };
        var scenarios = new[] { "missing", "wrong-audience", "unknown-caller", "expired", "wrong-key" };

        foreach (var owner in owners)
        {
            foreach (var scenario in scenarios)
            {
                yield return new object[] { owner, scenario };
            }
        }
    }

    [Theory]
    [MemberData(nameof(InvalidCredentials))]
    public async Task InvalidCredentials_ReturnUnauthorized(string owner, string scenario)
    {
        await using var app = await StartAsync(owner);
        using var client = app.GetTestClient();
        var token = CreateInvalidToken(owner, scenario);

        var status = await SendAsync(client, GuildProbePath, token);

        Assert.Equal(HttpStatusCode.Unauthorized, status);
    }

    [Theory]
    [InlineData("playback", false)]
    [InlineData("playback", true)]
    [InlineData("playlists", false)]
    [InlineData("playlists", true)]
    [InlineData("discovery", false)]
    [InlineData("discovery", true)]
    [InlineData("identity", false)]
    [InlineData("identity", true)]
    public async Task MissingOrMismatchedDelegation_ReturnsForbidden(string owner, bool hasDifferentGuild)
    {
        await using var app = await StartAsync(owner);
        using var client = app.GetTestClient();
        var actor = hasDifferentGuild ? new InternalActor(42, 456) : null;
        var token = InternalTokenIssuer.Create(GatewayCaller, owner, GatewayKey, actor);

        // Unsigned headers in SendAsync claim guild 123; only signed claims may authorize the probe.
        var status = await SendAsync(client, GuildProbePath, token);

        Assert.Equal(HttpStatusCode.Forbidden, status);
    }

    [Fact]
    public async Task TypedGatewayClient_AuthenticatesAgainstPlayback()
    {
        await using var app = await StartAsync("playback");
        using var httpClient = app.GetTestClient();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["InternalClients:AllowInsecureHttp"] = "true",
                ["InternalClients:playback:BaseAddress"] = httpClient.BaseAddress!.AbsoluteUri,
                ["InternalClients:playback:Key"] = Convert.ToBase64String(GatewayKey)
            })
            .Build();

        var internalClientSettings = InternalClientSettings.Read(configuration, GatewayCaller, "playback");
        var playbackServiceClient = new PlaybackServiceClient(httpClient, internalClientSettings);

        var probeResult = await playbackServiceClient.ProbeAsync();
        var guildResult = await playbackServiceClient.ProbeGuildAsync(new InternalActor(42, 123));

        Assert.Equal(InternalCallStatus.Success, probeResult);
        Assert.Equal(InternalCallStatus.Success, guildResult);
    }

    [Fact]
    public async Task LongLivedToken_ReturnsUnauthorized()
    {
        await using var app = await StartAsync("playback");
        using var client = app.GetTestClient();
        var token = CreateToken("playback", DateTimeOffset.UtcNow, 600);

        var status = await SendAsync(client, ProbePath, token);

        Assert.Equal(HttpStatusCode.Unauthorized, status);
    }

    [Fact]
    public async Task PartiallyDelegatedToken_ReturnsUnauthorized()
    {
        await using var app = await StartAsync("playback");
        using var client = app.GetTestClient();
        var actorClaim = new Claim("actor_id", "42");
        var token = CreateToken("playback", DateTimeOffset.UtcNow, 60, actorClaim);

        var status = await SendAsync(client, ProbePath, token);

        Assert.Equal(HttpStatusCode.Unauthorized, status);
    }

    [Fact]
    public async Task ConfiguredCaller_WithOwnKey_ReturnsNoContent()
    {
        await using var app = await StartAsync("identity", allowPlayback: true);
        using var client = app.GetTestClient();
        var token = InternalTokenIssuer.Create("playback", "identity", PlaybackKey);

        var status = await SendAsync(client, ProbePath, token);

        Assert.Equal(HttpStatusCode.NoContent, status);
    }

    [Fact]
    public async Task ConfiguredCaller_WithAnotherCallersKey_ReturnsUnauthorized()
    {
        await using var app = await StartAsync("identity", allowPlayback: true);
        using var client = app.GetTestClient();
        var token = InternalTokenIssuer.Create("playback", "identity", GatewayKey);

        var status = await SendAsync(client, ProbePath, token);

        Assert.Equal(HttpStatusCode.Unauthorized, status);
    }

    [Fact]
    public async Task DisabledAuthentication_DoesNotExposeProbe()
    {
        await using var app = await StartAsync("playback", enabled: false);
        using var client = app.GetTestClient();

        var status = await SendAsync(client, ProbePath, null);

        Assert.Equal(HttpStatusCode.NotFound, status);
    }

    [Fact]
    public void UnknownCallerConfiguration_FailsClosed()
    {
        var builder = WebApplication.CreateBuilder();

        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["InternalAuth:Enabled"] = "true",
            ["InternalAuth:Callers:playlists"] = Convert.ToBase64String(GatewayKey)
        });

        Assert.Throws<InvalidOperationException>(() =>
            PlaybackAuthentication.Register(builder.Services, builder.Configuration));
    }

    private static async Task<WebApplication> StartAsync(
        string owner,
        bool allowPlayback = false,
        bool enabled = true)
    {
        var builder = WebApplication.CreateBuilder();

        builder.WebHost.UseTestServer();

        var settings = new Dictionary<string, string?>
        {
            ["InternalAuth:Enabled"] = enabled.ToString(),
            ["InternalAuth:Callers:mobile-gateway"] = Convert.ToBase64String(GatewayKey)
        };

        if (allowPlayback)
        {
            settings["InternalAuth:Callers:playback"] = Convert.ToBase64String(PlaybackKey);
        }

        builder.Configuration.AddInMemoryCollection(settings);

        var registered = owner switch
        {
            "playback" => PlaybackAuthentication.Register(builder.Services, builder.Configuration),
            "playlists" => PlaylistsAuthentication.Register(builder.Services, builder.Configuration),
            "discovery" => DiscoveryAuthentication.Register(builder.Services, builder.Configuration),
            "identity" => IdentityAuthentication.Register(builder.Services, builder.Configuration),
            _ => throw new ArgumentOutOfRangeException(nameof(owner))
        };

        var app = builder.Build();

        if (registered)
        {
            MapProbeEndpoints(app, owner);
        }

        await app.StartAsync();

        return app;
    }

    private static void MapProbeEndpoints(WebApplication app, string owner)
    {
        switch (owner)
        {
            case "playback":
                PlaybackAuthentication.Map(app);
                break;
            case "playlists":
                PlaylistsAuthentication.Map(app);
                break;
            case "discovery":
                DiscoveryAuthentication.Map(app);
                break;
            case "identity":
                IdentityAuthentication.Map(app);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(owner));
        }
    }

    private static async Task<HttpStatusCode> SendAsync(HttpClient client, string path, string? token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);

        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        request.Headers.Add("X-Actor-Id", "42");
        request.Headers.Add("X-Guild-Id", "123");
        request.Headers.Add("X-Correlation-Id", "invalid-correlation");

        using var response = await client.SendAsync(request);

        if (response.StatusCode != HttpStatusCode.NotFound)
        {
            var correlationId = response.Headers.GetValues("X-Correlation-Id").Single();

            Assert.True(Guid.TryParseExact(correlationId, "N", out _));
        }

        return response.StatusCode;
    }

    private static string? CreateInvalidToken(string owner, string scenario)
    {
        var actor = new InternalActor(42, 123);

        return scenario switch
        {
            "missing" => null,
            "wrong-audience" => InternalTokenIssuer.Create(GatewayCaller, "wrong-audience", GatewayKey, actor),
            "unknown-caller" => InternalTokenIssuer.Create("unknown-caller", owner, GatewayKey, actor),
            "expired" => CreateToken(owner, DateTimeOffset.UtcNow.AddMinutes(-3), 60),
            "wrong-key" => InternalTokenIssuer.Create(GatewayCaller, owner, PlaybackKey, actor),
            _ => throw new ArgumentOutOfRangeException(nameof(scenario))
        };
    }

    private static string CreateToken(
        string owner,
        DateTimeOffset issuedAt,
        int lifetimeSeconds,
        params Claim[] additionalClaims)
    {
        var issuedClaim = new Claim(
            JwtRegisteredClaimNames.Iat,
            issuedAt.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture),
            ClaimValueTypes.Integer64);

        var credentials = new SigningCredentials(new SymmetricSecurityKey(GatewayKey), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: GatewayCaller,
            audience: owner,
            claims: additionalClaims.Prepend(issuedClaim),
            notBefore: issuedAt.UtcDateTime,
            expires: issuedAt.AddSeconds(lifetimeSeconds).UtcDateTime,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
