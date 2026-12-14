using Lavalink4NET.Players;
using MelodiasMario.Playback.Core.AudioEffects.Models;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Models;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using Moq;

namespace MelodiasMario.Playback.Tests.UnitTests.Service.Music;

[Trait("Category", "Unit")]
public sealed class GuildPlaybackSessionsTests
{
    private const ulong Guild = 123;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private static readonly LeaveResult Success = new(LeavePhaseState.Succeeded, LeavePhaseState.Succeeded,
        LeavePhaseState.Succeeded, LeavePhaseState.Succeeded, LeavePhaseState.Succeeded,
        LeavePhaseState.Succeeded, LeavePhaseState.Succeeded);

    private readonly GuildPlaybackSessions _sessions = new();
    private readonly ILavalinkPlayer _player = Mock.Of<ILavalinkPlayer>(p => p.GuildId == Guild);

    private Task<PlaybackSession> JoinAsync() =>
        _sessions.JoinAsync(Guild, () => Task.CompletedTask, () => Task.FromResult(_player),
            _ => Task.CompletedTask, (_, _) => Task.FromResult(Success));

    [Fact]
    public async Task LeaveFencesStaleWorkEvenIfSdkReusesPlayer()
    {
        var old = await JoinAsync();
        var binding = _sessions.ToCore(old).Player;
        var held = _sessions.ReserveControl(old, "old");
        var waiting = _sessions.ReserveControlAsync(old, "waiting");
        await _sessions.LeaveAsync(Guild, _ => Task.FromResult(Success)).WaitAsync(Timeout);
        await Assert.ThrowsAsync<PlaybackSessionExpiredException>(() => waiting.WaitAsync(Timeout));

        var current = await JoinAsync();
        var next = _sessions.ReserveControl(current, "new");
        _sessions.ReleaseControl(held);
        _sessions.Players.Release(binding);

        Assert.Null(_sessions.Players.TryResolve(binding));
        Assert.Same(_player, _sessions.CaptureCurrent(Guild)?.Player);
        Assert.NotSame(binding, _sessions.ToCore(current).Player);
        Assert.False(_sessions.IsCurrent(old));
        Assert.False(_sessions.OnTrackEnded(old, "track", (_, _) => throw new InvalidOperationException()));
        Assert.Throws<PlaybackSessionExpiredException>(() => _sessions.RememberConfirmedVolume(old, 0.3f));
        _sessions.ValidateControl(current, next);
    }

    [Fact]
    public async Task CancelledWaiterCannotReleaseOwnerOrBlockNextWaiter()
    {
        var session = await JoinAsync();
        var first = _sessions.ReserveControl(session, "first");
        using var cancel = new CancellationTokenSource();
        var cancelled = _sessions.ReserveControlAsync(session, "cancel", cancel.Token);
        cancel.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelled.WaitAsync(Timeout));
        var waiting = _sessions.ReserveControlAsync(session, "next");
        Assert.False(waiting.IsCompleted);
        _sessions.ReleaseControl(first);
        var next = await waiting.WaitAsync(Timeout);
        _sessions.ReleaseControl(first);
        _sessions.ValidateControl(session, next);
    }

    [Fact]
    public async Task PendingEndIsDeliveredExactlyOnceAfterConfirmation()
    {
        var session = await JoinAsync();
        var held = _sessions.ReserveControl(session, "start");
        var operation = Guid.NewGuid();
        _sessions.BeginAttempt(session, operation, held);
        _sessions.BindAttempt(session, operation, 42, "track");
        var delivered = new TaskCompletionSource<(Guid, long)>(TaskCreationOptions.RunContinuationsAsynchronously);
        Task Callback(Guid id, long item)
        {
            delivered.SetResult((id, item));
            return Task.CompletedTask;
        }

        Assert.True(_sessions.OnTrackEnded(session, "track", Callback));
        Assert.False(_sessions.OnTrackEnded(session, "track", Callback));
        Assert.False(delivered.Task.IsCompleted);
        _sessions.CompleteAttempt(session, operation);

        Assert.Equal((operation, 42L), await delivered.Task.WaitAsync(Timeout));
        Assert.False(_sessions.OnTrackEnded(session, "track", Callback));
        Assert.Null(_sessions.GetReadyAttemptId(session));
        Assert.Null(_sessions.GetReadyQueueItemId(session));
    }

    [Fact]
    public async Task LeaveSharesCleanupAndDrainsTransportAndMutationBeforeRelease()
    {
        var session = await JoinAsync();
        var transport = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var mutation = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var running = _sessions.RunTransportAsync(session, () => transport.Task);
        var writing = _sessions.MutateAsync(session, () => mutation.Task);
        var leave = _sessions.LeaveAsync(Guild, player =>
        {
            Assert.Same(_player, player);
            Assert.True(transport.Task.IsCompletedSuccessfully);
            Assert.True(mutation.Task.IsCompletedSuccessfully);
            return Task.FromResult(Success);
        });

        Assert.Same(leave, _sessions.LeaveAsync(Guild, _ => throw new InvalidOperationException()));
        Assert.Null(_sessions.CaptureCurrent(Guild));
        await Assert.ThrowsAsync<PlaybackSessionExpiredException>(() =>
            _sessions.RunTransportAsync(session, () => Task.FromResult(true)));
        transport.SetResult(true);
        await running.WaitAsync(Timeout);
        Assert.False(leave.IsCompleted);
        mutation.SetResult(true);
        await writing.WaitAsync(Timeout);
        Assert.True((await leave.WaitAsync(Timeout)).FullySucceeded);
        Assert.Null(_sessions.Players.Find(Guild, _player));
    }

    [Fact]
    public async Task FailedCleanupQuarantinesPlayerUntilSuccessfulRetry()
    {
        var session = await JoinAsync();
        var filters = new PlaybackFilterState();
        _sessions.RememberConfirmedVolume(session, 0.4f);
        _sessions.ConfirmFilters(session, filters);
        var result = await _sessions.LeaveAsync(Guild, _ =>
            Task.FromResult(Success with
            {
                RemoteDisconnected = LeavePhaseState.Unknown
            })).WaitAsync(Timeout);

        Assert.False(result.FullySucceeded);
        Assert.NotNull(_sessions.Players.Find(Guild, _player));
        await Assert.ThrowsAsync<PlaybackOperationBusyException>(JoinAsync);
        Assert.Same(filters, _sessions.GetConfirmedFilters(Guild));
        var retry = _sessions.RetryClosingCleanup(Guild, player =>
        {
            Assert.Same(_player, player);
            return Task.FromResult(Success);
        });
        Assert.NotNull(retry);
        await retry.WaitAsync(Timeout);
        Assert.Null(_sessions.Players.Find(Guild, _player));
        await JoinAsync();
        await _sessions.LeaveWithDefaultAudioAsync(Guild, _ => Task.FromResult(Success)).WaitAsync(Timeout);
        Assert.Null(_sessions.GetConfirmedFilters(Guild));
        Assert.Null(_sessions.GetConfirmedVolume(Guild));
    }

    [Fact]
    public async Task OrphanAfterCompletedLeaveGetsItsOwnCleanup()
    {
        await JoinAsync();
        await _sessions.LeaveAsync(Guild, _ => Task.FromResult(Success)).WaitAsync(Timeout);
        var orphan = Mock.Of<ILavalinkPlayer>();
        ILavalinkPlayer? cleaned = null;
        await _sessions.CleanupUnownedPlayerAsync(Guild, orphan, player =>
        {
            cleaned = player;
            return Task.FromResult(Success);
        }).WaitAsync(Timeout);

        Assert.Same(orphan, cleaned);
        Assert.Null(_sessions.Players.Find(Guild, orphan));
        Assert.True(_sessions.IsCurrent(await JoinAsync()));
    }
}
