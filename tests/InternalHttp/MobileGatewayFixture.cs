using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using MelodiasMario.MobileGateway;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace MelodiasMario.InternalHttp.IntegrationTests;

internal static class MobileGatewayFixture
{
    private static readonly string SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));

    internal static HttpResponseMessage Reply(object value, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status)
        {
            Content = JsonContent.Create(value)
        };

    internal static HttpClient Authorized(WebApplication app, ulong userId = 42)
    {
        var client = app.GetTestClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token(userId));
        return client;
    }

    internal static string Token(ulong userId = 42) => new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
        "fixture", "mobile", [new Claim("sub", userId.ToString())], expires: DateTime.UtcNow.AddMinutes(2),
        signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)), SecurityAlgorithms.HmacSha256)));

    internal static async Task<WebApplication> StartAsync(
        Func<HttpRequestMessage, HttpResponseMessage> send,
        WebApplication? playback = null,
        WebApplication? playlists = null,
        WebApplication? identity = null,
        Action<IServiceCollection>? configureServices = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        var config = builder.Configuration;
        config["APP_AUTH_SIGNING_KEY"] = SigningKey;
        config["APP_AUTH_ISSUER"] = "fixture";
        config["APP_AUTH_AUDIENCE"] = "mobile";
        config["DISCORD_OAUTH_ANDROID_REDIRECT_URI"] = "mobile://login";
        config["InternalClients:Enabled"] = "true";
        foreach (var owner in new[] { "playback", "identity", "discovery", "playlists" })
        {
            config[$"InternalClients:{owner}:Key"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
            config[$"InternalClients:{owner}:BaseAddress"] = $"https://{owner}.invalid";
        }
        if (playback is not null)
        {
            config["InternalClients:playback:Key"] = playback.Configuration["InternalAuth:Callers:mobile-gateway"];
        }
        if (playlists is not null)
        {
            config["InternalClients:playlists:Key"] = playlists.Configuration["InternalAuth:Callers:mobile-gateway"];
        }
        if (identity is not null)
        {
            config["InternalClients:identity:Key"] = identity.Configuration["InternalAuth:Callers:mobile-gateway"];
        }
        MobileApi.Register(builder.Services, config);
        foreach (var name in new[] { "identity", "playlists", "discovery-search", "discovery-content", "PlaybackCommands" })
        {
            builder.Services.AddHttpClient(name).ConfigurePrimaryHttpMessageHandler(
                () => name switch
                {
                    "PlaybackCommands" when playback is not null => playback.GetTestServer().CreateHandler(),
                    "identity" when identity is not null => identity.GetTestServer().CreateHandler(),
                    "playlists" when playlists is not null => playlists.GetTestServer().CreateHandler(),
                    _ => new StubHttpMessageHandler((request, _) => Task.FromResult(send(request)))
                });
        }
        configureServices?.Invoke(builder.Services);
        var app = builder.Build();
        MobileApi.Map(app);
        await app.StartAsync();
        return app;
    }
}
