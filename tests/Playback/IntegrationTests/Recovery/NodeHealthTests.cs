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
            if (writes) routes.ReportCommand(routes.Current!, false);
            await monitor.InspectAsync(default);
        }

        Assert.Equal(backup, signal.IsCompleted);
        Assert.Equal(!backup, routes.Online);
        Assert.Equal(backup ? "two" : "one", routes.Candidate.Host);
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
