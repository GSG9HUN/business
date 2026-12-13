using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MelodiasMario.MobileGateway;
using MelodiasMario.Playback.Contracts.BotCommands.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace MelodiasMario.InternalHttp.IntegrationTests;

public sealed class MobileGatewayTests
{
    private static readonly string SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));

    [Fact]
    public async Task PublicRoutesAndAuthenticationSurviveCutover()
    {
        await using var app = await StartAsync(_ => throw new InvalidOperationException("Unexpected owner request."));
        var endpoints = ((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints).OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText!.StartsWith("/api/", StringComparison.Ordinal)).ToArray();
        string[] expected =
        [
            "DELETE /api/guilds/{guildId}/discovery/favorites/{favoriteId:long}",
            "DELETE /api/guilds/{guildId}/queue",
            "DELETE /api/guilds/{guildId}/queue/{trackNumber:int}",
            "DELETE /api/playlists/{playlistId:long}",
            "DELETE /api/playlists/{playlistId:long}/tracks/{trackNumber:int}",
            "GET /api/auth/discord/callback",
            "GET /api/commands/{commandId}",
            "GET /api/guilds",
            "GET /api/guilds/{guildId}",
            "GET /api/guilds/{guildId}/discovery/{kind}",
            "GET /api/guilds/{guildId}/music-search",
            "GET /api/guilds/{guildId}/music-search/capabilities",
            "GET /api/guilds/{guildId}/music-settings",
            "GET /api/guilds/{guildId}/playback/audio-effects",
            "GET /api/guilds/{guildId}/player",
            "GET /api/guilds/{guildId}/playlists",
            "GET /api/guilds/{guildId}/queue",
            "GET /api/playlists/{playlistId:long}",
            "GET /api/profile",
            "GET /api/profile/me",
            "GET /api/status",
            "PATCH /api/guilds/{guildId}/playback/repeat-mode",
            "PATCH /api/guilds/{guildId}/queue/{trackIndex:int}/move-to/{targetIndex:int}",
            "PATCH /api/playlists/{playlistId:long}/artwork",
            "PATCH /api/playlists/{playlistId:long}/rename",
            "PATCH /api/profile/settings",
            "POST /api/auth/discord/start",
            "POST /api/auth/exchange",
            "POST /api/auth/logout",
            "POST /api/auth/refresh",
            "POST /api/guilds/{guildId}/discovery/favorites/current",
            "POST /api/guilds/{guildId}/music-settings",
            "POST /api/guilds/{guildId}/playback/audio-effects",
            "POST /api/guilds/{guildId}/playback/audio-effects/presets",
            "POST /api/guilds/{guildId}/playback/seek",
            "POST /api/guilds/{guildId}/playback/volume",
            "POST /api/guilds/{guildId}/playback/{commandName}",
            "POST /api/guilds/{guildId}/playlists",
            "POST /api/guilds/{guildId}/playlists/from-queue",
            "POST /api/guilds/{guildId}/playlists/import",
            "POST /api/guilds/{guildId}/queue/enqueue",
            "POST /api/guilds/{guildId}/queue/shuffle",
            "POST /api/playlists/{playlistId:long}/load",
            "POST /api/playlists/{playlistId:long}/tracks",
        ];
        Assert.Equal(expected, endpoints.Select(e => e.Metadata.GetMetadata<IHttpMethodMetadata>()!.HttpMethods.Single()
            + " " + e.RoutePattern.RawText!.TrimEnd('/')).Order(StringComparer.Ordinal));
        foreach (var endpoint in endpoints)
        {
            var path = endpoint.RoutePattern.RawText!;
            Assert.Equal(!path.StartsWith("/api/auth/", StringComparison.Ordinal) && path != "/api/status",
                endpoint.Metadata.GetMetadata<IAuthorizeData>() is not null);
        }
        using var http = app.GetTestClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/api/guilds/123/queue")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.PostAsync("/hubs/mobile/negotiate", null)).StatusCode);
        var token = Token();
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/api/guilds?access_token=" + token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await http.PostAsync("/hubs/mobile/negotiate?access_token=" + token, null)).StatusCode);
    }

    [Fact]
    public async Task RedirectEscapesTicketAndDeniedGuildNeverReachesPlayback()
    {
        await using var app = await StartAsync(request => request.RequestUri!.AbsolutePath switch
        {
            "/internal/v1/identity/auth/callback" => Reply(new { value = "a&b" }),
            "/internal/v1/identity/guilds/access" => Reply(new { value = 3 }),
            _ => throw new InvalidOperationException("Unexpected owner request.")
        });
        using var http = Authorized(app);
        var redirect = await http.GetAsync("/api/auth/discord/callback?code=x&state=y");
        Assert.Equal(HttpStatusCode.Found, redirect.StatusCode);
        Assert.Equal("mobile://login?ticket=a%26b", redirect.Headers.Location!.OriginalString);
        var denied = await http.PostAsync("/api/guilds/123/playback/pause", null);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.True(denied.Headers.CacheControl!.NoStore);
        Assert.Equal("""{"errorCode":"PremiumRequired","errorMessage":"not premium member"}""", await denied.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task DiscoveryOutageDoesNotBreakQueueOrDuplicateCommands()
    {
        var submissions = 0;
        await using var app = await StartAsync(request =>
        {
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            switch (request.RequestUri!.AbsolutePath)
            {
                case "/internal/v1/identity/guilds/access":
                    return Reply(new
                    {
                        value = 0
                    });
                case "/internal/v1/me/favorites":
                    throw new HttpRequestException();
                case "/internal/v1/playback/views/read/queue/123":
                case "/internal/v1/playback/views/read/display/123":
                    return Reply(new
                    {
                        guildId = 123,
                        data = Array.Empty<object>()
                    });
                case "/internal/v1/playback/commands":
                    submissions++;
                    var body = request.Content!.ReadFromJsonAsync<SubmitBotCommand>().GetAwaiter().GetResult();
                    Assert.Equal(new SubmitBotCommand(123, 42, "leave", null, "key-1"), body);
                    return Reply(new BotCommandContract("cmd", 123, 42, "leave", "Pending", null,
                        DateTimeOffset.UtcNow, null, null, null), HttpStatusCode.Accepted);
                default:
                    throw new InvalidOperationException("Unexpected owner request.");
            }
        });
        using var http = Authorized(app);
        var failed = await http.GetAsync("/api/guilds/123/discovery/favorites");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, failed.StatusCode);
        Assert.Equal("""{"errorCode":"ProviderUnavailable"}""", await failed.Content.ReadAsStringAsync());
        Assert.Equal("""{"guildId":"123","trackCount":0,"tracks":[],"displayTracks":[]}""",
            await http.GetStringAsync("/api/guilds/123/queue"));
        http.DefaultRequestHeaders.Add("Idempotency-Key", "key-1");
        var command = await http.PostAsync("/api/guilds/123/playback/stop", null);
        Assert.Equal(HttpStatusCode.Accepted, command.StatusCode);
        Assert.Equal("/api/commands/cmd", command.Headers.Location!.OriginalString);
        Assert.Equal("""{"commandId":"cmd","type":"leave","state":"pending"}""", await command.Content.ReadAsStringAsync());
        Assert.Equal(1, submissions);
    }

    [Fact]
    public async Task PlaylistUsesMetadataBeforeGuildScopeAndPreservesLocation()
    {
        await using var app = await StartAsync(request => request.RequestUri!.AbsolutePath switch
        {
            "/internal/v1/identity/guilds/access" => Reply(new { value = 0 }),
            "/internal/v1/guilds/123/playlists" => Reply(new { status = "Created", playlistId = 5 }),
            "/internal/v1/playlists/5/metadata" => Reply(new { id = 5, guildId = 123, name = "Mix" }),
            "/internal/v1/guilds/123/playlists/tracks/query" => Reply(Array.Empty<object>()),
            _ => throw new InvalidOperationException("Unexpected owner request.")
        });
        using var http = Authorized(app);
        var result = await http.PostAsJsonAsync("/api/guilds/123/playlists", new
        {
            name = " Mix "
        });
        Assert.Equal(HttpStatusCode.Created, result.StatusCode);
        Assert.Equal("/api/playlists/5", result.Headers.Location!.OriginalString);
        Assert.Equal("""{"id":"5","name":"Mix","songCount":0,"duration":0,"artworkUri":null}""", await result.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync(result.Headers.Location)).StatusCode);
    }

    [Theory]
    [InlineData(true, HttpStatusCode.GatewayTimeout)]
    [InlineData(false, HttpStatusCode.BadGateway)]
    public async Task IdentityFailureNeverAuthorizesACommand(bool timeout, HttpStatusCode status)
    {
        await using var app = await StartAsync(request =>
        {
            Assert.Equal("/internal/v1/identity/guilds/access", request.RequestUri!.AbsolutePath);
            return timeout ? throw new TaskCanceledException() : Reply(new
            {
                missing = true
            });
        });
        using var http = Authorized(app);
        var response = await http.PostAsync("/api/guilds/123/playback/pause", null);
        Assert.Equal(status, response.StatusCode);
        Assert.True(response.Headers.CacheControl!.NoStore);
    }

    [Fact]
    public async Task QueueSnapshotKeepsOccurrenceOrderAndRequestKey()
    {
        await using var app = await StartAsync(request =>
        {
            switch (request.RequestUri!.AbsolutePath)
            {
                case "/internal/v1/identity/guilds/access":
                    return Reply(new
                    {
                        value = 0
                    });
                case "/internal/v1/playback/views/capture":
                    return Reply(new
                    {
                        guildId = 123,
                        data = new
                        {
                            duration = 100,
                            items = new[] { 9, 2 }.Select(id => new { id, identifier = "encoded", url = "https://music.invalid/a" })
                        }
                    });
                case "/internal/v1/guilds/123/playlist-snapshots":
                    var body = request.Content!.ReadFromJsonAsync<JsonElement>().GetAwaiter().GetResult();
                    Assert.Equal("save-1", body.GetProperty("requestId").GetString());
                    Assert.Equal(new[] { 9, 2 }, body.GetProperty("tracks").EnumerateArray().Select(x => x.GetProperty("occurrenceId").GetInt32()));
                    return Reply(new
                    {
                        playlistId = 15
                    }, HttpStatusCode.Created);
                default:
                    throw new InvalidOperationException("Unexpected owner request.");
            }
        });
        using var http = Authorized(app);
        http.DefaultRequestHeaders.Add("Idempotency-Key", "save-1");
        var response = await http.PostAsJsonAsync("/api/guilds/123/playlists/from-queue", new
        {
            playlistName = "Mix",
            queueItemIds = new[] { "9", "2" },
            trackUrls = new[] { "https://music.invalid/a", "https://music.invalid/a" }
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("save-1", response.Headers.GetValues("Idempotency-Key").Single());
        Assert.Equal("""{"id":"15","name":"Mix","songCount":2,"duration":100,"artworkUri":null}""", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ReconnectAfterGatewayRestartResyncsAllThreeSnapshotsAcrossAVersionGap()
    {
        for (var restart = 0; restart < 2; restart++)
        {
            var polls = 0;
            var checks = 0;
            HttpResponseMessage Access()
            {
                Interlocked.Increment(ref checks);
                return Reply(new
                {
                    value = 0
                });
            }
            await using var app = await StartAsync(request => request.RequestUri!.AbsolutePath switch
            {
                "/internal/v1/identity/guilds/access" => Access(),
                "/internal/v1/playback/events" => Reply(new PlaybackEventPage(123, Interlocked.Increment(ref polls) == 1 ? 7 : 12, [])),
                "/internal/v1/playback/views/read/presence" => Reply(new Dictionary<string, object>()),
                "/internal/v1/playback/views/read/state/123" => Reply(new { guildId = 123, data = new { guildId = 123 } }),
                "/internal/v1/playback/views/read/queue/123" or "/internal/v1/playback/views/read/display/123" =>
                    Reply(new
                    {
                        guildId = 123,
                        data = Array.Empty<object>()
                    }),
                _ => throw new InvalidOperationException("Unexpected owner request.")
            });
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            var ct = timeout.Token;
            var client = app.GetTestServer().CreateWebSocketClient();
            using var socket = await client.ConnectAsync(new Uri("ws://localhost/hubs/mobile?access_token=" + Token()), ct);
            await SendAsync("""{"protocol":"json","version":1}""");
            var buffer = new byte[16384];
            var handshake = await socket.ReceiveAsync(buffer.AsMemory(), ct);
            Assert.StartsWith("{}", Encoding.UTF8.GetString(buffer, 0, handshake.Count));
            await SendAsync("""{"type":1,"invocationId":"1","target":"JoinGuildAsync","arguments":["123"]}""");
            var seen = new HashSet<string>();
            var pending = "";
            while (seen.Count < 3)
            {
                var response = await socket.ReceiveAsync(buffer.AsMemory(), ct);
                Assert.Equal(WebSocketMessageType.Text, response.MessageType);
                var frames = (pending + Encoding.UTF8.GetString(buffer, 0, response.Count)).Split('\u001e');
                pending = frames[^1];
                foreach (var frame in frames[..^1])
                {
                    using var document = JsonDocument.Parse(frame);
                    var message = document.RootElement;
                    Assert.False(message.TryGetProperty("error", out _), frame);
                    if (message.GetProperty("type").GetInt32() != 1)
                    {
                        continue;
                    }
                    var payload = message.GetProperty("arguments")[0];
                    Assert.Equal("123", payload.GetProperty("guildId").GetString());
                    var name = message.GetProperty("target").GetString()!;
                    Assert.Equal(name, payload.GetProperty("eventName").GetString());
                    Assert.Equal(JsonValueKind.Object, payload.GetProperty("snapshot").ValueKind);
                    seen.Add(name);
                }
            }
            Assert.True(seen.SetEquals(["PlaybackSnapshotChanged", "QueueSnapshotChanged", "GuildBotStatusChanged"]));
            Assert.True(polls >= 3 && checks >= 4);
            await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, null, ct);

            ValueTask SendAsync(string frame) => socket.SendAsync(Encoding.UTF8.GetBytes(frame + "\u001e").AsMemory(),
                WebSocketMessageType.Text, true, ct);
        }
    }

    private static HttpResponseMessage Reply(object value, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status)
        {
            Content = JsonContent.Create(value)
        };

    private static HttpClient Authorized(WebApplication app)
    {
        var client = app.GetTestClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token());
        return client;
    }

    private static string Token() => new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
        "fixture", "mobile", [new Claim("sub", "42")], expires: DateTime.UtcNow.AddMinutes(2),
        signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)), SecurityAlgorithms.HmacSha256)));

    private static async Task<WebApplication> StartAsync(Func<HttpRequestMessage, HttpResponseMessage> send)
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
        MobileApi.Register(builder.Services, config);
        foreach (var name in new[] { "identity", "playlists", "discovery-search", "discovery-content", "PlaybackCommands" })
        {
            builder.Services.AddHttpClient(name).ConfigurePrimaryHttpMessageHandler(
                () => new StubHttpMessageHandler((request, _) => Task.FromResult(send(request))));
        }
        var app = builder.Build();
        MobileApi.Map(app);
        await app.StartAsync();
        return app;
    }
}
