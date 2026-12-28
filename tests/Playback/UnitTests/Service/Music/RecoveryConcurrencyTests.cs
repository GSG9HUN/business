using System.Net;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Playback.UseCases;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Recovery;
using MelodiasMario.Playback.Infrastructure.Lavalink.Connections;

namespace MelodiasMario.Playback.Tests.UnitTests.Service.Music;

public sealed class RecoveryConcurrencyTests
{
    [Fact]
    public async Task RepairSerializesMutationsAndLeaveDrainsBeforeNewGeneration()
    {
        var fx = new PlaybackControlFixture();
        var session = await fx.StartAsync();
        var lease = await fx.Sessions.ReserveControlAsync(session, "RepairPlayer");
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var operation = fx.Sessions.RunTransportAsync(session, async () =>
        {
            await gate.Task;
            fx.Sessions.ValidateControl(session, lease);
            return true;
        });
        try
        {
            var results = await Task.WhenAll(
                new PausePlaybackUseCase(fx.Executor).ExecuteAsync(fx.Target),
                new SeekPlaybackUseCase(fx.Positions).ExecuteAsync(fx.Target, "00:20"),
                new SetVolumeUseCase(fx.Executor).ExecuteAsync(fx.Target, "65"));
            Assert.All(results, result => Assert.Equal(PlaybackControlStatus.Busy, result.Status));
            Assert.Throws<PlaybackOperationBusyException>(() => fx.Sessions.ReserveControl(session, "Skip"));
            var ok = LeavePhaseState.Succeeded;
            var leave = fx.Sessions.LeaveIfCurrentAsync(session,
                _ => Task.FromResult(new LeaveResult(ok, ok, ok, ok, ok, ok, ok)));
            Assert.False(leave.IsCompleted);
            gate.SetResult();
            await Assert.ThrowsAsync<PlaybackSessionExpiredException>(() => operation);
            await leave.WaitAsync(TimeSpan.FromSeconds(4));
            var replacement = await fx.JoinAsync();
            Assert.NotEqual(session.Generation, replacement.Generation);
            Assert.False(fx.Sessions.IsCurrent(session));
            Assert.True(fx.Sessions.IsCurrent(replacement));
        }
        finally
        {
            gate.TrySetResult();
            fx.Sessions.ReleaseControl(lease);
        }
    }

    [Fact]
    public async Task OldResponseCannotAcknowledgeAReplacementEvenWithSameSessionId()
    {
        var routes = new LavalinkRoutes(new Uri("http://primary"), null);
        routes.Ready("s");
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var http = new HttpClient(new NodeRoutingHandler(routes) { InnerHandler = new LateReply(gate.Task) });
        var call = http.GetAsync("http://primary/v4/sessions/s/players/7");
        routes.Offline();
        routes.Ready("s");
        gate.SetResult();
        await Assert.ThrowsAsync<HttpRequestException>(() => call);
    }

    private sealed class LateReply(Task wait) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            await wait.WaitAsync(ct);
            return new(HttpStatusCode.OK);
        }
    }
}
