using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using MelodiasMario.Playback.Contracts.BotCommands.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Xunit;
using static MelodiasMario.InternalHttp.IntegrationTests.MobileGatewayFixture;

namespace MelodiasMario.InternalHttp.IntegrationTests;

public sealed class MobileGatewayTests
{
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
            "GET /api/guilds/{guildId}/playback/volume",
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

                    var body = request.Content!
                        .ReadFromJsonAsync<SubmitBotCommand>()
                        .GetAwaiter()
                        .GetResult();

                    Assert.Equal(new SubmitBotCommand(123, 42, BotControlCommandTypes.Pause, null, "key-1"), body);

                    return Reply(new BotCommandContract("cmd", 123, 42, BotControlCommandTypes.Pause, "Pending", null, DateTimeOffset.UtcNow, null, null, null), HttpStatusCode.Accepted);

                default:
                    throw new InvalidOperationException("Unexpected owner request.");
            }
        });

        using var http = Authorized(app);

        var failed = await http.GetAsync(
            "/api/guilds/123/discovery/favorites");

        Assert.Equal(
            HttpStatusCode.ServiceUnavailable,
            failed.StatusCode);

        Assert.Equal(
            """{"errorCode":"ProviderUnavailable"}""",
            await failed.Content.ReadAsStringAsync());

        Assert.Equal(
            """{"guildId":"123","trackCount":0,"tracks":[],"displayTracks":[]}""",
            await http.GetStringAsync("/api/guilds/123/queue"));

        http.DefaultRequestHeaders.Add(
            "Idempotency-Key",
            "key-1");

        var command = await http.PostAsync(
            "/api/guilds/123/playback/pause",
            null);

        Assert.Equal(
            HttpStatusCode.Accepted,
            command.StatusCode);

        Assert.Equal(
            "/api/commands/cmd",
            command.Headers.Location!.OriginalString);

        Assert.Equal(
            """{"commandId":"cmd","type":"pause","state":"pending"}""",
            await command.Content.ReadAsStringAsync());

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
            playlistName = " Mix "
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
    public async Task VolumeRecoveryReadsOnlyAuthorizedPlaybackState()
    {
        await using var app = await StartAsync(request => request.RequestUri!.AbsolutePath switch
        {
            "/internal/v1/identity/guilds/access" => Reply(new { value = 0 }),
            "/internal/v1/playback/views/read/state/123" =>
                Reply(new
                {
                    guildId = 123,
                    data = new
                    {
                        guildId = 123,
                        volumePercent = 0
                    }
                }),
            _ => throw new InvalidOperationException("Volume recovery must not load the queue or presence.")
        });

        using var http = Authorized(app);
        var volume = await http.GetFromJsonAsync<JsonElement>("/api/guilds/123/playback/volume");
        Assert.Equal(0, volume.GetProperty("volumePercent").GetInt32());
        Assert.Single(volume.EnumerateObject());
    }

    [Theory]
    [InlineData("Volume", "VolumeChanged", "VolumeChanged")]
    [InlineData("Playback,Volume", "VolumeChanged", "PlaybackSnapshotChanged")]
    public async Task VolumeUpdatesRespectTheRequestedWireFormat(string topics, string change, string baseline)
    {
        var polls = 0;
        var item = new PlaybackEventEnvelope(Guid.NewGuid(), 8, "playback_state_updates", "VolumeChanged", null, PayloadJson: """{"volumePercent":75}""", StreamVersion: 1);
        await using var app = await StartAsync(request => request.RequestUri!.AbsolutePath switch
        {
            "/internal/v1/identity/guilds/access" => Reply(new { value = 0 }),
            "/internal/v1/playback/events" => Interlocked.Increment(ref polls) switch
            {
                1 => Reply(new PlaybackEventPage(123, 7, [])),
                2 => Reply(new PlaybackEventPage(123, 8, [item])),
                _ => Reply(new PlaybackEventPage(123, 8, []))
            },
            "/internal/v1/playback/views/read/state/123" =>
                Reply(new
                {
                    guildId = 123,
                    data = new
                    {
                        guildId = 123,
                        volumePercent = 75
                    }
                }),
            "/internal/v1/playback/views/read/presence" when topics != "Volume" =>
                Reply(new Dictionary<string, object>()),
            "/internal/v1/playback/views/read/queue/123" or "/internal/v1/playback/views/read/display/123"
                when topics != "Volume" => Reply(new
                {
                    guildId = 123,
                    data = Array.Empty<object>()
                }),
            _ => throw new InvalidOperationException("Unexpected owner request.")
        });

        var messages = await MobileHubFixture.ReceiveGuildEventsAsync(app, 2, topics);
        Assert.Equal(change, messages[0].Target);
        Assert.Equal("VolumeChanged", messages[0].Payload.GetProperty("eventName").GetString());
        Assert.Equal(baseline, messages[1].Target);
        Assert.True(messages[1].Payload.GetProperty("reset").GetBoolean());
        Assert.All(messages, message =>
        {
            Assert.Equal(8L, message.Payload.GetProperty("version").GetInt64());
            var value = message.Target == "VolumeChanged"
                ? message.Payload
                : message.Payload.GetProperty("snapshot");
            Assert.Equal(75, value.GetProperty("volumePercent").GetInt32());
        });
    }

    [Fact]
    public async Task AddingSettingsOnTheSameSocketDoesNotRepeatTheQueueCapture()
    {
        await using var app = await StartAsync(request => request.RequestUri!.AbsolutePath switch
        {
            "/internal/v1/identity/guilds/access" => Reply(new { value = 0 }),
            "/internal/v1/playback/events" => Reply(new PlaybackEventPage(123, 7, [])),
            "/internal/v1/playback/views/read/queue/123" or "/internal/v1/playback/views/read/display/123" =>
                Reply(new
                {
                    guildId = 123,
                    data = Array.Empty<object>()
                }),
            _ => throw new InvalidOperationException("Unexpected owner request.")
        });

        var messages = await MobileHubFixture.ReceiveGuildEventsAsync(app, 2, "Queue", "Queue,Settings");
        Assert.Equal("QueueSnapshotChanged", messages[0].Target);
        Assert.Equal("ServerSettingsChanged", messages[1].Target);
        Assert.True(messages[1].Payload.GetProperty("reset").GetBoolean());
    }

    [Fact]
    public async Task QueueSubscriptionPreservesTheOperationAndReceivesOneCallbackBeforeRecovery()
    {
        var polls = 0;
        var item = new PlaybackEventEnvelope(Guid.NewGuid(), 8, "queue_updates", "QueueShuffled", null, PayloadJson: null, StreamVersion: 1);
        await using var app = await StartAsync(request => request.RequestUri!.AbsolutePath switch
        {
            "/internal/v1/identity/guilds/access" => Reply(new { value = 0 }),
            "/internal/v1/playback/events" => Interlocked.Increment(ref polls) switch
            {
                1 => Reply(new PlaybackEventPage(123, 7, [])),
                2 => Reply(new PlaybackEventPage(123, 8, [item], QueueVersion: 1)),
                _ => Reply(new PlaybackEventPage(123, 8, [], QueueVersion: 1))
            },
            "/internal/v1/playback/views/read/queue/123" or "/internal/v1/playback/views/read/display/123" =>
                Reply(new
                {
                    guildId = 123,
                    data = Array.Empty<object>()
                }),
            _ => throw new InvalidOperationException("Unexpected non-queue read.")
        });

        var messages = await MobileHubFixture.ReceiveGuildEventsAsync(app, 2, topics: "Queue");
        Assert.All(messages, message =>
        {
            Assert.Equal("QueueSnapshotChanged", message.Target);
            Assert.Equal(8L, message.Payload.GetProperty("version").GetInt64());
        });
        Assert.Equal("QueueShuffled", messages[0].Payload.GetProperty("eventName").GetString());
        Assert.False(messages[0].Payload.GetProperty("reset").GetBoolean());
        Assert.True(messages[1].Payload.GetProperty("reset").GetBoolean());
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
            var messages = await MobileHubFixture.ReceiveGuildEventsAsync(app, 3, "Playback,Queue,BotStatus");
            var seen = new HashSet<string>();
            foreach (var (name, payload) in messages)
            {
                Assert.Equal(name, payload.GetProperty("eventName").GetString());
                Assert.Equal(12L, payload.GetProperty("version").GetInt64());
                Assert.True(payload.GetProperty("reset").GetBoolean());
                Assert.Equal(JsonValueKind.Object, payload.GetProperty("snapshot").ValueKind);
                seen.Add(name);
            }
            Assert.True(seen.SetEquals(["PlaybackSnapshotChanged", "QueueSnapshotChanged", "GuildBotStatusChanged"]));
            Assert.True(polls >= 3 && checks >= 4);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(75)]
    [InlineData(200)]
    public async Task VolumePayloadIsForwardedWithoutReadingCurrentPlaybackState(int volumePercent)
    {
        var polls = 0;
        var stateReads = 0;

        var item = new PlaybackEventEnvelope(
            EventId: Guid.NewGuid(),
            Version: 8,
            Channel: "playback_state_updates",
            EventName: "VolumeChanged",
            Command: null,
            PayloadJson: JsonSerializer.Serialize(new
            {
                volumePercent
            }),
            StreamVersion: 1
        );

        await using var app = await StartAsync(request =>
        {
            switch (request.RequestUri!.AbsolutePath)
            {
                case "/internal/v1/identity/guilds/access":
                    return Reply(new
                    {
                        value = 0
                    });

                case "/internal/v1/playback/events":
                    return Interlocked.Increment(ref polls) switch
                    {
                        1 => Reply(new PlaybackEventPage(123, 7, [])),
                        2 => Reply(new PlaybackEventPage(123, 8, [item])),
                        _ => Reply(new PlaybackEventPage(123, 8, []))
                    };

                case "/internal/v1/playback/views/read/state/123":
                    Interlocked.Increment(ref stateReads);

                    return Reply(new
                    {
                        guildId = 123,
                        data = new
                        {
                            guildId = 123,
                            volumePercent
                        }
                    });

                default:
                    throw new InvalidOperationException(
                        "Unexpected owner request."
                    );
            }
        });

        var messages = await MobileHubFixture.ReceiveGuildEventsAsync(app, 2, "Volume");

        Assert.Equal("VolumeChanged", messages[0].Target);

        Assert.Equal(volumePercent, messages[0].Payload.GetProperty("volumePercent").GetInt32());

        Assert.True(messages[1].Payload.GetProperty("reset").GetBoolean());

        Assert.Equal(1, stateReads);
    }
    [Theory]
    [InlineData("PlaybackPaused", "PlaybackStateDelta", false)]
    [InlineData("PlaybackResumed", "PlaybackStateDelta", false)]
    [InlineData("PlaybackPositionChanged", "PlaybackStateDelta", false)]
    [InlineData("RepeatModeChanged", "RepeatModeDelta", false)]
    [InlineData("PlaybackPaused", "PlaybackSnapshotChanged", true)]
    [InlineData("CurrentTrackChanged", "PlaybackSnapshotChanged", false)]
    public async Task VerifiedPlaybackDelivery(string operation, string callback, bool invalid)
    {
        var polls = 0;
        var stateReads = 0;
        var json = invalid ? "{}" : operation == "RepeatModeChanged" ?
            """{"isRepeating":true,"isRepeatingList":false}""" : JsonSerializer.Serialize(new
            {
                playbackOperationId = Guid.NewGuid(),
                isPaused = operation == "PlaybackPaused",
                positionSeconds = 13,
                positionUpdatedAtUtc = DateTimeOffset.UtcNow
            });
        var item = new PlaybackEventEnvelope(Guid.NewGuid(), 8, "playback_state_updates",
            operation, null, operation == "CurrentTrackChanged" ? null : json, 3);
        await using var app = await StartAsync(request =>
        {
            switch (request.RequestUri!.AbsolutePath)
            {
                case "/internal/v1/identity/guilds/access":
                    return Reply(new
                    {
                        value = 0
                    });
                case "/internal/v1/playback/events":
                    return Interlocked.Increment(ref polls) switch
                    {
                        <= 3 => Reply(new PlaybackEventPage(123, 7, [], 2)),
                        4 => Reply(new PlaybackEventPage(123, 8, [item], 3)),
                        _ => Reply(new PlaybackEventPage(123, 8, [], 3))
                    };
                case "/internal/v1/playback/views/read/state/123":
                    Interlocked.Increment(ref stateReads);
                    return Reply(new
                    {
                        guildId = 123,
                        data = new
                        {
                            guildId = 123,
                            volumePercent = 75
                        }
                    });
                case "/internal/v1/playback/views/read/presence":
                    return Reply(new Dictionary<string, object>());
                case "/internal/v1/playback/views/read/queue/123":
                case "/internal/v1/playback/views/read/display/123":
                    return Reply(new
                    {
                        guildId = 123,
                        data = Array.Empty<object>()
                    });
                default:
                    throw new InvalidOperationException("Unexpected request.");
            }
        });
        var messages = await MobileHubFixture.ReceiveGuildEventsAsync(app, 2, "Playback,Volume");
        Assert.True(messages[0].Payload.GetProperty("reset").GetBoolean());
        Assert.Equal(callback, messages[1].Target);
        Assert.Equal(3, messages[1].Payload.GetProperty("streamVersion").GetInt64());
        Assert.Equal(callback == "PlaybackSnapshotChanged" ? 2 : 1, stateReads);
        if (invalid)
        {
            Assert.True(messages[1].Payload.GetProperty("reset").GetBoolean());
        }
        else
        {
            Assert.Equal(operation, messages[1].Payload.GetProperty("eventName").GetString());
        }
    }

    [Theory]
    [InlineData("stop")]
    [InlineData("leave")]
    public async Task UnsupportedPlaybackActionIsRejected(string name)
    {
        await using var app = await StartAsync(request =>
            request.RequestUri!.AbsolutePath == "/internal/v1/identity/guilds/access"
                ? Reply(new
                {
                    value = 0
                })
                : throw new InvalidOperationException("Unexpected owner request."));

        using var http = Authorized(app);

        http.DefaultRequestHeaders.Add("Idempotency-Key", "reject-1");

        using var response = await http.PostAsync($"/api/guilds/123/playback/{name}", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

}
