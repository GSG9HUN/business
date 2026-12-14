using Lavalink4NET.Players;
using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.Lifecycle.Internal;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Infrastructure.Lavalink.Playback;
using Moq;

namespace MelodiasMario.Playback.Tests.UnitTests.Service.Music;

[Trait("Category", "Unit")]
public sealed class PlayerConnectionTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
    private static readonly LeaveResult Success = new(LeavePhaseState.Succeeded, LeavePhaseState.Succeeded,
        LeavePhaseState.Succeeded, LeavePhaseState.Succeeded, LeavePhaseState.Succeeded,
        LeavePhaseState.Succeeded, LeavePhaseState.Succeeded);

    private readonly LavalinkPlayerRegistry _players = new();
    private readonly Mock<IPlayerConnection> _adapter = new();
    private readonly PlaybackSessionStore<string> _store;
    private readonly PlayerConnection<string> _connection;

    public PlayerConnectionTests()
    {
        _store = new PlaybackSessionStore<string>(_players);
        _connection = new PlayerConnection<string>(_store, _adapter.Object);
    }

    [Fact]
    public async Task CompetingJoinDoesNotAbortFirstGeneration()
    {
        var pending = new TaskCompletionSource<PlayerHandle>(TaskCreationOptions.RunContinuationsAsynchronously);
        _adapter.Setup(a => a.JoinAsync(1, 2, default)).Returns(pending.Task);
        _adapter.Setup(a => a.IsRegisteredAsync(It.IsAny<PlayerHandle>(), default)).ReturnsAsync(true);
        var first = _connection.JoinAsync(1, 2, _ => { }, default);
        await Assert.ThrowsAsync<PlaybackOperationBusyException>(() =>
            _connection.JoinAsync(1, 2, _ => { }, default));
        Assert.Equal("joining", _store.GetConnectionPhase(1));
        pending.SetResult(_players.Bind(1, Mock.Of<ILavalinkPlayer>()));
        var session = await first.WaitAsync(Timeout);
        Assert.True(_store.IsCurrent(session));
        _adapter.Verify(a => a.JoinAsync(1, 2, default), Times.Once);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CancellationFencesLateCompletionAndCleansUpOnce(bool dispatched)
    {
        using var deadline = new CancellationTokenSource();
        var pending = new TaskCompletionSource<PlayerHandle>(TaskCreationOptions.RunContinuationsAsynchronously);
        var preparation = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cleanup = new TaskCompletionSource<Task<LeaveResult>>(TaskCreationOptions.RunContinuationsAsynchronously);
        _adapter.Setup(a => a.PrepareAsync(deadline.Token)).Returns(dispatched ? Task.CompletedTask : preparation.Task);
        _adapter.Setup(a => a.JoinAsync(1, 2, deadline.Token)).Returns(pending.Task);
        _adapter.Setup(a => a.CleanupAsync(1, It.IsAny<PlayerHandle?>(), dispatched)).ReturnsAsync(Success);

        var joining = _connection.JoinAsync(1, 2, task =>
        {
            if (task is Task<LeaveResult> leave)
            {
                cleanup.TrySetResult(leave);
            }
            else
            {
                _ = task.ContinueWith(t => t.Exception, TaskContinuationOptions.OnlyOnFaulted);
            }
        }, deadline.Token);
        deadline.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => joining.WaitAsync(Timeout));
        var leaveTask = await cleanup.Task.WaitAsync(Timeout);
        Assert.Equal("closing", _store.GetConnectionPhase(1));
        Assert.False(leaveTask.IsCompleted);

        PlayerHandle? candidate = null;
        if (dispatched)
        {
            candidate = _players.Bind(1, Mock.Of<ILavalinkPlayer>());
            pending.SetResult(candidate);
        }
        else
        {
            preparation.SetResult();
            _adapter.Verify(a => a.JoinAsync(1, 2, It.IsAny<CancellationToken>()), Times.Never);
        }

        Assert.True((await leaveTask.WaitAsync(Timeout)).FullySucceeded);
        _adapter.Verify(a => a.CleanupAsync(1, candidate, dispatched), Times.Once);
        Assert.Equal("disconnected", _store.GetConnectionPhase(1));
        Assert.Null(_store.CaptureCurrent(1));
        if (candidate is not null)
        {
            Assert.Null(_players.TryResolve(candidate));
        }
    }

    [Fact]
    public async Task ReplacedPlayerIsNeverPublishedAfterRestoringAudio()
    {
        var handle = _players.Bind(1, Mock.Of<ILavalinkPlayer>());
        _adapter.Setup(a => a.JoinAsync(1, 2, default)).ReturnsAsync(handle);
        _adapter.Setup(a => a.IsRegisteredAsync(handle, default)).ReturnsAsync(false);
        _adapter.Setup(a => a.CleanupAsync(1, handle, true)).ReturnsAsync(Success);
        Task? cleanup = null;

        await Assert.ThrowsAsync<PlaybackSessionExpiredException>(() =>
            _connection.JoinAsync(1, 2, task => cleanup = task, default));

        Assert.NotNull(cleanup);
        await cleanup.WaitAsync(Timeout);
        _adapter.Verify(a => a.RestoreAsync(handle, null, default), Times.Once);
        Assert.Null(_store.CaptureCurrent(1));
        Assert.Null(_players.TryResolve(handle));
    }

    [Fact]
    public async Task RemoteVoiceEvidenceMustMatchCurrentVoiceSession()
    {
        var probe = new Mock<IPlaybackRecoveryProbe>();
        probe.Setup(p => p.IsVoiceConnectedAsync("node", 1, "voice", 2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var voice = new VoiceConnection("node", 1, "voice", 2);
        Assert.True(await voice.ConfirmAsync(probe.Object, () => voice, default));
        Assert.False(await voice.ConfirmAsync(probe.Object, () => voice with { VoiceSessionId = "other" }, default));
        Assert.False(await voice.ConfirmAsync(probe.Object, () => voice with { ChannelId = 3 }, default));
        Assert.False(await voice.ConfirmAsync(probe.Object, () => null, default));
    }
}
