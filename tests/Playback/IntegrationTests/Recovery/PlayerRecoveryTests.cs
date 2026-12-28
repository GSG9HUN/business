using System.Net;
using System.Text.Json.Nodes;
using Lavalink4NET;
using Lavalink4NET.Players;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;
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
    [InlineData("token", "voice.test", 200, Repair.Waiting)]
    [InlineData("expired-after-accept", "voice.test", 200, Repair.Waiting)]
    [InlineData("expired", "voice.test", 400, Repair.Rejoin)]
    [InlineData(null, null, 200, Repair.Rejoin)]
    [InlineData("", "voice.test", 200, Repair.Rejoin)]
    [InlineData("token", "", 200, Repair.Rejoin)]
    [InlineData("token", "voice.test", 503, Repair.Waiting)]
    public async Task MissingPlayerUsesVoiceOnlyWhenCredentialsExist(
        string? token, string? endpoint, int status, Repair expected)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        await using var app = builder.Build();
        const string url = "/v4/sessions/node/players";
        JsonObject? sent = null;
        var writes = 0;
        app.MapGet(url, () => Results.Json(Array.Empty<string>()));
        app.MapGet(url + "/7", () => Volatile.Read(ref writes) == 0 ? Results.NotFound() : Results.Json(new
        {
            guildId = "7",
            state = new { connected = token != "expired-after-accept" },
            voice = new { sessionId = "discord", channelId = "12" }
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
        var probe = new PlaybackRemoteProbe(factory.Object, options, routes);
        var sessions = new GuildPlaybackSessions();
        var player = Mock.Of<ILavalinkPlayer>(p => p.GuildId == 7UL && p.VoiceChannelId == 12UL
            && p.SessionId == "node" && p.Volume == .75f);
        var session = await sessions.JoinAsync(7, () => Task.CompletedTask, () => Task.FromResult(player),
            _ => Task.CompletedTask, (_, _) => throw new InvalidOperationException());
        var queue = new Mock<IQueueRepository>();
        queue.Setup(x => x.GetPendingStartsAsync(7, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var recovery = new PlayerRecovery(routes, sessions, queue.Object, probe, factory.Object, options)
        {
            ReadVoice = _ => new RecoveryVoice("discord", endpoint, token)
        };

        if (status == 503)
        {
            await Assert.ThrowsAsync<HttpRequestException>(() => recovery.CheckAsync(session, 12, false, limit.Token));
        }
        else
        {
            Assert.Equal(expected, await recovery.CheckAsync(session, 12, false, limit.Token));
        }

        Assert.True(sessions.IsCurrent(session));
        if (string.IsNullOrEmpty(endpoint) || string.IsNullOrEmpty(token))
        {
            Assert.Equal(0, writes);
            return;
        }
        if (status == 200)
        {
            var next = await recovery.CheckAsync(session, 12, true, limit.Token);
            Assert.Equal(token == "expired-after-accept" ? Repair.Rejoin : Repair.Healthy, next);
        }

        Assert.Equal(1, writes);
        Assert.Equal(75, sent!["volume"]!.GetValue<int>());
        Assert.Equal("discord", sent["voice"]!["sessionId"]!.ToString());
        Assert.Equal("12", sent["voice"]!["channelId"]!.ToString());
        Assert.Equal(token, sent["voice"]!["token"]!.ToString());
        Assert.False(sent.ContainsKey("track"));
    }
}
