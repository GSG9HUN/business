using System.Net;
using System.Text.Json.Nodes;
using Lavalink4NET;
using Lavalink4NET.Players;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;
using MelodiasMario.Playback.Tests.Fixtures;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace MelodiasMario.Playback.Tests.IntegrationTests.Recovery;

public sealed class PlayerRecoveryTests
{
    [Theory]
    [InlineData("token", "voice.test", 200)]
    [InlineData("expired-after-accept", "voice.test", 200)]
    [InlineData("expired", "voice.test", 400)]
    [InlineData(null, null, 200)]
    [InlineData("", "voice.test", 200)]
    [InlineData("token", "", 200)]
    [InlineData("token", "voice.test", 503)]
    public async Task MissingPlayerUsesVoiceOnlyWhenCredentialsExist(
        string? token, string? endpoint, int status)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        await using var app = builder.Build();
        const string url = "/v4/sessions/node/players";
        JsonObject? sent = null;
        var writes = 0;
        app.MapGet(url, () => Results.Json(Array.Empty<string>()));
        app.MapGet(url + "/7", () => Volatile.Read(ref writes) == 0 || status != 200 ? Results.NotFound() : Results.Json(new
        {
            guildId = "7",
            state = new
            {
                connected = token != "expired-after-accept"
            },
            voice = new
            {
                sessionId = "discord",
                channelId = "12"
            }
        }));
        app.MapMethods(url + "/7", ["PATCH"], async (HttpContext ctx) =>
        {
            Interlocked.Increment(ref writes);
            Assert.Equal("true", ctx.Request.Query["noReplace"].ToString());
            sent = (await JsonNode.ParseAsync(ctx.Request.Body))!.AsObject();
            return Results.StatusCode(status);
        });
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await app.StartAsync(limit.Token);
        var uri = new Uri(app.Urls.Single());
        var routes = new LavalinkRoutes(uri, null);
        routes.Ready("node");
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(x => x.CreateClient("PlaybackRecovery")).Returns(() => new HttpClient());
        var options = Options.Create(new AudioServiceOptions { BaseAddress = uri, Passphrase = "local" });
        var sessions = new GuildPlaybackSessions();
        var player = Mock.Of<ILavalinkPlayer>(p => p.GuildId == 7UL && p.VoiceChannelId == 12UL
            && p.SessionId == "node" && p.Volume == .75f);
        Mock.Get(player).SetupGet(p => p.ConnectionState).Returns(new PlayerConnectionState(true, null));
        var session = await sessions.JoinAsync(7, () => Task.CompletedTask, () => Task.FromResult(player),
            _ => Task.CompletedTask, (_, _) => throw new InvalidOperationException());
        var queue = new Mock<IQueueRepository>();
        queue.Setup(x => x.GetPendingStartsAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var recovery = new PlayerRecovery(routes, sessions, queue.Object, factory.Object, options)
        {
            ReadVoice = _ => new RecoveryVoice("discord", endpoint, token)
        };

        var clock = new RecoveryTestClock();
        var window = new PlayerRecoveryWindow(clock);
        var scope = new RecoveryScope(session.Generation, routes.ConnectionNumber, 1, 12);
        Task<RecoveryDecision> Inspect() => recovery.CheckAsync(7, session, scope, window,
            new VoiceObservation(12, "discord"), true, limit.Token);

        Assert.Equal("ConfirmRemoteLoss", (await Inspect()).Reason);
        Assert.Equal(0, writes);
        clock.Advance(5);
        if (status == 503)
        {
            await Assert.ThrowsAsync<HttpRequestException>(Inspect);
            Assert.Equal("ConfirmRemoteLoss", (await Inspect()).Reason);
            Assert.Equal(1, writes);
            return;
        }

        var canRepair = !string.IsNullOrEmpty(endpoint) && !string.IsNullOrEmpty(token);
        Assert.Equal(canRepair ? Repair.Waiting : Repair.RefreshVoice, (await Inspect()).Action);
        Assert.True(sessions.IsCurrent(session));
        if (!canRepair)
        {
            window.RecordRefresh(false);
        }

        var restored = canRepair && status == 200 && token != "expired-after-accept";
        clock.Advance(5);
        Assert.Equal(restored ? Repair.Healthy : Repair.Waiting, (await Inspect()).Action);
        clock.Advance(10);
        if (!restored && canRepair)
        {
            Assert.Equal(Repair.RefreshVoice, (await Inspect()).Action);
            window.RecordRefresh(false);
            clock.Advance(10);
        }

        Assert.Equal(restored ? Repair.Healthy : Repair.Rejoin, (await Inspect()).Action);
        if (!canRepair)
        {
            Assert.Equal(0, writes);
            return;
        }

        Assert.Equal(1, writes);
        Assert.Equal(75, sent!["volume"]!.GetValue<int>());
        Assert.Equal("discord", sent["voice"]!["sessionId"]!.ToString());
        Assert.Equal("12", sent["voice"]!["channelId"]!.ToString());
        Assert.Equal(token, sent["voice"]!["token"]!.ToString());
        Assert.False(sent.ContainsKey("track"));
    }
}
