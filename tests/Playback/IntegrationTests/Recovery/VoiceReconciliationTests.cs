using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using DSharpPlus;
using DSharpPlus.Extensions;
using DSharpPlus.Net.Gateway;
using Lavalink4NET;
using Lavalink4NET.Players;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Host.Runtime.Configuration;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;
using MelodiasMario.Playback.Tests.Fixtures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace MelodiasMario.Playback.Tests.IntegrationTests.Recovery;

public sealed class VoiceReconciliationTests
{
    [Theory]
    [InlineData(true, false, "discord", "SdkRegistrationMissing")]
    [InlineData(false, false, "discord", "SdkRegistrationMissing")]
    [InlineData(true, true, "old", "DiscordSessionUnconfirmed")]
    public async Task ConnectedPlayerSurvivesCacheLoss(bool owned, bool registered, string discordSession, string reason)
    {
        var requests = 0;
        var sessions = new GuildPlaybackSessions();
        var routes = Routes();
        var recovery = Create(sessions, routes, request =>
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.EndsWith("/players/7", request.RequestUri!.AbsolutePath);
            requests++;
            return new(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    guildId = "7",
                    state = new
                    {
                        connected = true
                    },
                    voice = new
                    {
                        sessionId = "discord",
                        channelId = "12"
                    }
                })
            };
        });

        var player = Mock.Of<ILavalinkPlayer>(p => p.GuildId == 7UL && p.VoiceChannelId == 12UL);
        var session = owned ? await sessions.JoinAsync(7, () => Task.CompletedTask, () => Task.FromResult(player),
            _ => Task.CompletedTask, (_, _) => throw new InvalidOperationException()) : null;
        var clock = new RecoveryTestClock();
        var window = new PlayerRecoveryWindow(clock);
        var scope = new RecoveryScope(session?.Generation, routes.ConnectionNumber, 1, 12);
        for (var pass = 0; pass < 8; pass++)
        {
            var decision = await recovery.CheckAsync(7, session, scope, window,
                new VoiceObservation(12, discordSession), registered, default);
            Assert.Equal(Repair.Waiting, decision.Action);
            Assert.Equal(reason, decision.Reason);
            Assert.Equal(RemotePlayerState.Connected, decision.Evidence.Remote);
            clock.Advance(5);
        }

        Assert.Equal(8, requests);
        Assert.True(session is null || sessions.IsCurrent(session));
        Mock.Get(player).Verify(p => p.StopAsync(It.IsAny<CancellationToken>()), Times.Never);
        Mock.Get(player).Verify(p => p.DisconnectAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("[{}]", false)]
    [InlineData("[{\"guildId\":\"7\"}]", false)]
    [InlineData("[]", true)]
    public async Task StartupNeedsCorroboratedAbsence(string players, bool canJoin)
    {
        var routes = Routes();
        var recovery = Create(new(), routes, request =>
            request.RequestUri!.AbsolutePath.EndsWith("/players", StringComparison.Ordinal)
                ? new(HttpStatusCode.OK)
                {
                    Content = new StringContent(players)
                }
                : new(HttpStatusCode.NotFound));

        var result = await recovery.CheckAsync(7, null, new(null, routes.ConnectionNumber, 1, 12),
            new(TimeProvider.System), new(null, null), false, default);
        Assert.Equal(canJoin ? Repair.Rejoin : Repair.Waiting, result.Action);
    }

    [Fact]
    public async Task FinalProbeDetectsRecoveryBeforeCleanup()
    {
        var routes = Routes();
        var connected = false;
        var recovery = Create(new(), routes, _ => new(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new
            {
                guildId = "7",
                state = new
                {
                    connected
                }
            })
        });
        var scope = new RecoveryScope(1, routes.ConnectionNumber, 1, 12);
        var discord = new VoiceObservation(12, "discord");
        var player = Mock.Of<ILavalinkPlayer>(p => p.GuildId == 7UL && p.VoiceChannelId == 12UL);
        var clock = new RecoveryTestClock();
        var window = new PlayerRecoveryWindow(clock);

        RecoveryDecision decision = default;
        for (var pass = 0; pass <= 4; pass++)
        {
            var observation = await recovery.ConfirmAsync(7, scope, discord, player, false, default);
            decision = window.Evaluate(scope, observation);
            clock.Advance(5);
        }

        Assert.Equal(Repair.Rejoin, decision.Action);
        connected = true;
        var latest = await recovery.ConfirmAsync(7, scope, discord, player, false, default);
        Assert.NotEqual(decision.Evidence, latest);
        Assert.Equal(Repair.Waiting, window.Evaluate(scope, latest).Action);
    }

    [Fact]
    public async Task GatewayVoiceUpdateIsSuppressedWhileRemotePlayerIsConnected()
    {
        var sessions = new GuildPlaybackSessions();
        var player = Mock.Of<ILavalinkPlayer>(p => p.GuildId == 7UL && p.VoiceChannelId == 12UL);
        var session = await sessions.JoinAsync(7, () => Task.CompletedTask, () => Task.FromResult(player),
            _ => Task.CompletedTask, (_, _) => throw new InvalidOperationException());
        var audio = new Mock<IAudioService>();
        audio.Setup(a => a.Players.GetPlayerAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync(player);
        var recovery = Create(sessions, Routes(), _ => new(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new
            {
                guildId = "7",
                state = new
                {
                    connected = true
                }
            })
        });
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDiscordClient("test-token", DiscordIntents.Guilds);
        services.AddSingleton(Mock.Of<IGatewayClient>());
        using var provider = services.BuildServiceProvider();
        var gateway = new GatewaySessions();
        var transport = new DiscordVoiceTransport(audio.Object, sessions, recovery, gateway,
            provider.GetRequiredService<DiscordClient>(), new DiscordVoiceRecovery(gateway, NullLogger<DiscordVoiceRecovery>.Instance),
            Options.Create(new PlaybackLifecycleOptions()), NullLogger<DiscordVoiceTransport>.Instance);

        await transport.SendVoiceUpdateAsync(sessions.ToCore(session), 12, default);

        Mock.Get(player).VerifyGet(p => p.DiscordClient, Times.Never);
        Assert.True(sessions.IsCurrent(session));
    }

    [Fact]
    public async Task NodeChangeDuringGetRejectsStaleLoss()
    {
        var routes = Routes();
        var recovery = Create(new(), routes, _ =>
        {
            routes.Ready("new-node");
            return new(HttpStatusCode.NotFound);
        });
        await Assert.ThrowsAsync<HttpRequestException>(() => recovery.ProbeAsync(7, default));
    }

    [Fact]
    public async Task FreshPairRepairsDisconnectedPlayerWithVoiceOnly()
    {
        var sessions = new GuildPlaybackSessions();
        var player = Mock.Of<ILavalinkPlayer>(p => p.GuildId == 7UL && p.VoiceChannelId == 12UL);
        var session = await sessions.JoinAsync(7, () => Task.CompletedTask, () => Task.FromResult(player),
            _ => Task.CompletedTask, (_, _) => throw new InvalidOperationException());
        var routes = Routes();
        var writes = 0;
        Task<string>? body = null;
        var recovery = Create(sessions, routes, request =>
        {
            if (request.Method == HttpMethod.Patch)
            {
                Assert.Equal("?noReplace=true", request.RequestUri!.Query);
                writes++;
                body = request.Content!.ReadAsStringAsync();
                return new(HttpStatusCode.OK);
            }

            return new(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    guildId = "7",
                    state = new
                    {
                        connected = false
                    },
                    voice = new
                    {
                        sessionId = "old"
                    }
                })
            };
        });

        var clock = new RecoveryTestClock();
        var window = new PlayerRecoveryWindow(clock);
        var scope = new RecoveryScope(session.Generation, routes.ConnectionNumber, 0, 12);
        Task<RecoveryDecision> Inspect(RecoveryVoice? pair = null) =>
            recovery.CheckAsync(7, session, scope, window, new VoiceObservation(pair is null ? null : 12UL, pair?.SessionId),
                true, default, fresh: pair);
        Assert.Equal(Repair.Waiting, (await Inspect()).Action);
        clock.Advance(5);
        Assert.Equal(Repair.RefreshVoice, (await Inspect()).Action);
        Assert.Equal(0, writes);

        var refresh = new DiscordVoiceRecovery(new GatewaySessions(), NullLogger<DiscordVoiceRecovery>.Instance);
        var pair = await refresh.RequestAsync(7, 42, scope, _ =>
        {
            refresh.OnServer(7, "voice.test", "fresh");
            refresh.OnState(7, 42, 12, "new");
            return Task.CompletedTask;
        }, default);
        Assert.NotNull(pair);
        window.RecordRefresh(true);
        Assert.Equal("VoiceRepairSent", (await Inspect(pair)).Reason);
        Assert.Equal(1, writes);
        var patch = JsonNode.Parse(await body!)!.AsObject();
        Assert.Single(patch);
        Assert.Equal("new", patch!["voice"]!["sessionId"]!.ToString());
        Assert.Equal("fresh", patch["voice"]!["token"]!.ToString());
        Assert.True(sessions.IsCurrent(session));
        Mock.Get(player).Verify(p => p.StopAsync(It.IsAny<CancellationToken>()), Times.Never);
        Mock.Get(player).Verify(p => p.DisconnectAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private static LavalinkRoutes Routes()
    {
        var routes = new LavalinkRoutes(new Uri("http://node"), null);
        routes.Ready("node");
        return routes;
    }

    private static PlayerRecovery Create(GuildPlaybackSessions sessions, LavalinkRoutes routes,
        Func<HttpRequestMessage, HttpResponseMessage> respond)
    {
        var clients = new Mock<IHttpClientFactory>();
        clients.Setup(c => c.CreateClient("PlaybackRecovery")).Returns(() => new HttpClient(new Handler(respond)));
        return new PlayerRecovery(routes, sessions, Mock.Of<IQueueRepository>(), clients.Object,
            Options.Create(new AudioServiceOptions { BaseAddress = routes.Candidate, Passphrase = "local" }))
        {
            ReadVoice = _ => new RecoveryVoice("discord", "voice.test", "local")
        };
    }

    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(respond(request));
    }
}
