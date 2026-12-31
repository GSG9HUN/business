using System.Net;
using Lavalink4NET;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace MelodiasMario.Playback.Tests.IntegrationTests.Recovery;

public sealed class NodeHealthTests
{
    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public async Task RequiresHealthyBackupAndRepeatedFailures(bool backup, bool writes)
    {
        var routes = new LavalinkRoutes(new Uri("http://one"), new Uri("http://two"));
        routes.Ready("s");
        var signal = routes.SwitchRequested;
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient("PlaybackRecovery")).Returns(() => new HttpClient(new Handler(backup, writes)));
        var monitor = new NodeHealth(routes, factory.Object, Options.Create(new AudioServiceOptions { Passphrase = "local" }),
            TimeProvider.System, NullLogger<NodeHealth>.Instance);
        for (var i = 0; i < 3; i++)
        {
            Assert.True(routes.Online);
            if (writes)
            {
                routes.ReportCommand(routes.Current!, false);
            }

            await monitor.InspectAsync(default);
        }

        Assert.Equal(backup, signal.IsCompleted);
        Assert.Equal(!backup, routes.Online);
        Assert.Equal(backup ? "two" : "one", routes.Candidate.Host);
    }

    [Theory]
    [InlineData(false, false, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    public async Task FrozenPositionOnlyTriggersFailoverForActiveFiniteTracks(bool paused, bool live, bool switchExpected)
    {
        var clock = new ManualClock();
        var routes = new LavalinkRoutes(new Uri("http://one"), new Uri("http://two"));
        routes.Ready("s");
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient("PlaybackRecovery")).Returns(() => new HttpClient(new FrozenPlayer(paused, live)));
        var monitor = new NodeHealth(routes, factory.Object, Options.Create(new AudioServiceOptions { Passphrase = "local" }),
            clock, NullLogger<NodeHealth>.Instance);

        for (var i = 0; i < 6; i++)
        {
            Assert.True(routes.Online);
            await monitor.InspectAsync(default);
            clock.Seconds += 10;
        }

        Assert.Equal(switchExpected, routes.SwitchRequested.IsCompleted);
    }

    private sealed class ManualClock : TimeProvider
    {
        public long Seconds
        {
            get; set;
        }
        public override long GetTimestamp() => Seconds * TimestampFrequency;
    }

    private sealed class FrozenPlayer(bool paused, bool live) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var json = request.RequestUri!.Host == "two"
                ? """{"version":{"major":4}}"""
                : System.Text.Json.JsonSerializer.Serialize(new[]
                {
                    new
                    {
                        guildId = "7", paused,
                        state = new { connected = true, position = 1000 },
                        track = new { encoded = "a", info = new { isStream = live } }
                    }
                });
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) });
        }
    }

    private sealed class Handler(bool backup, bool writes) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var primary = request.RequestUri!.Host == "one";
            var ok = primary ? writes : backup;
            return Task.FromResult(new HttpResponseMessage(ok ? HttpStatusCode.OK : HttpStatusCode.ServiceUnavailable)
            {
                Content = new StringContent(primary ? "[]" : """{"version":{"major":4}}""")
            });
        }
    }
}
