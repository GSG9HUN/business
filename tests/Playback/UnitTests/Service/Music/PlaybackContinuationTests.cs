using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Playback.Internal;
using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Core.Playback.UseCases;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Queue.Models;
using MelodiasMario.Playback.Core.Queue.UseCases;
using Moq;

namespace MelodiasMario.Playback.Tests.UnitTests.Service.Music;

[Trait("Category", "Unit")]
public sealed class PlaybackContinuationTests
{
    private readonly Mock<IQueueRepository> _queue = new();
    private readonly Mock<IRepeatModeRepository> _repeat = new();
    private readonly Mock<IPlaybackControlTransport> _controls = new();
    private readonly Mock<IPlaybackContinuationContext> _context = new();
    private readonly PlaybackSessionStore<object> _sessions;
    private readonly Guid _attempt = Guid.NewGuid();
    private readonly QueueItemRecord _item = new(7, 123, 0, "source", null, null, null,
        QueueItemState.Played, null, null, DateTimeOffset.UtcNow, null, null);

    public PlaybackContinuationTests()
    {
        var transport = new Mock<IPlaybackTransport>();
        transport.Setup(t => t.GetCurrentTrack(It.IsAny<PlayerHandle>())).Returns("source");
        transport.Setup(t => t.MatchesTrackIdentity("source", "source")).Returns(true);
        _sessions = new(transport.Object);
        _controls.Setup(c => c.GetVoiceChannelId(It.IsAny<PlayerHandle>())).Returns(42UL);
        _controls.Setup(c => c.ReadTrack(It.IsAny<PlayerHandle>())).Returns(
            new CurrentTrackSnapshot(Guid.NewGuid(), "a", "t", TimeSpan.Zero, TimeSpan.FromMinutes(1), false, 50));
        _context.SetupGet(c => c.Feedback).Returns(Mock.Of<IPlaybackFeedback>());
        _queue.Setup(q => q.CompleteAttemptAsync(123, 7, _attempt, It.IsAny<bool>(), default)).ReturnsAsync(true);
        _queue.Setup(q => q.GetByIdAsync(7, default)).ReturnsAsync(_item);
        _queue.Setup(q => q.ClaimForStartAsync(123, It.IsAny<Guid>(), It.IsAny<long?>(), default))
            .ReturnsAsync(new QueueClaimResult(QueueClaimStatus.Empty));
        _queue.Setup(q => q.CloseBatchIfIdleAsync(123, default)).ReturnsAsync(true);
    }

    private TrackStarter Starter => new(_sessions, _queue.Object, Mock.Of<ITrackStartTransport>(), Mock.Of<ITrackStartRecovery>());
    private HandleTrackEndedUseCase End => new(_sessions, _queue.Object, new(_sessions, _queue.Object, _repeat.Object, Starter));
    private SkipTrackUseCase Skip => new(_sessions, _controls.Object, Starter, End);

    private async Task<PlaybackSession> JoinAsync(bool ready = false)
    {
        var session = await _sessions.JoinAsync(123, () => Task.CompletedTask, () => Task.FromResult(new PlayerHandle(123)),
            _ => Task.CompletedTask, (_, _) => throw new InvalidOperationException());
        if (ready)
        {
            var reservation = _sessions.ReserveControl(session, "start");
            _sessions.BeginAttempt(session, _attempt, reservation);
            _sessions.BindAttempt(session, _attempt, 7, "source");
            _sessions.CompleteAttempt(session, _attempt);
            _sessions.ReleaseControl(reservation);
        }

        return session;
    }

    private Task<PlaybackControlOutcome?> SkipAsync(PlaybackSession session, Guid? expected = null) =>
        Skip.ExecuteAsync(session, () => 42UL, expected, _ => Task.FromResult(true), _context.Object, default);

    [Fact]
    public async Task ConcurrentSkipStopsOnceReleasesBeforeContinuationAndConsumesDuplicate()
    {
        var session = await JoinAsync(true);
        var stop = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _controls.Setup(t => t.StopAsync(session.Player, default)).Returns(new ValueTask(stop.Task));
        var first = SkipAsync(session);
        await Assert.ThrowsAsync<PlaybackOperationBusyException>(() => SkipAsync(session));
        stop.SetResult();
        var result = await first.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.Equal(PlaybackControlStatus.Applied, result!.Status);
        Assert.False(_sessions.OnTrackEnded(session, "source", (_, _) => throw new InvalidOperationException()));
        _controls.Verify(t => t.StopAsync(session.Player, default), Times.Once);
        _queue.Verify(q => q.CompleteAttemptAsync(123, 7, _attempt, false, default), Times.Once);
        _context.Verify(c => c.NotifyEmptyAsync(), Times.Once);
    }

    [Fact]
    public async Task UnknownStopFencesFurtherCommandsWithoutCompletingOrReplaying()
    {
        var session = await JoinAsync(true);
        _controls.Setup(t => t.StopAsync(session.Player, default)).ThrowsAsync(new TimeoutException());
        Assert.Equal(PlaybackControlStatus.OutcomeUnknown, (await SkipAsync(session))!.Status);
        await Assert.ThrowsAsync<PlaybackOperationBusyException>(() => SkipAsync(session));
        _controls.Verify(t => t.StopAsync(session.Player, default), Times.Once);
        _queue.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task AStaleVoteOrEndDuringAuthorizationCannotStopAnotherAttempt()
    {
        var session = await JoinAsync(true);
        Assert.Equal(PlaybackControlStatus.Superseded, (await SkipAsync(session, Guid.NewGuid()))!.Status);
        var result = await Skip.ExecuteAsync(session, () => 42UL, _attempt, _ =>
            Task.FromResult(_sessions.OnTrackEnded(session, "source", (_, _) => Task.CompletedTask)), _context.Object, default);
        Assert.Equal(PlaybackControlStatus.Superseded, result!.Status);
        _controls.Verify(t => t.StopAsync(session.Player, default), Times.Never);
    }

    [Theory]
    [InlineData(PlaybackEndReason.Finished, RepeatMode.One, true, false)]
    [InlineData(PlaybackEndReason.Stopped, RepeatMode.One, false, false)]
    [InlineData(PlaybackEndReason.Finished, RepeatMode.None, false, true)]
    [InlineData(PlaybackEndReason.LoadFailed, RepeatMode.One, false, false)]
    public async Task OnlyNaturalCompletionCanRepeatOneOrRecommend(PlaybackEndReason reason, RepeatMode repeat,
        bool repeatOne, bool autoplay)
    {
        var session = await JoinAsync();
        _repeat.Setup(r => r.GetAsync(123, default)).ReturnsAsync(repeat);
        await End.ExecuteAsync(session, new(_attempt, 7), reason, _context.Object, default);
        _queue.Verify(q => q.CompleteAttemptAsync(123, 7, _attempt, reason == PlaybackEndReason.Finished, default), Times.Once);
        _queue.Verify(q => q.ClaimForStartAsync(123, It.IsAny<Guid>(), 7, default), Times.Exactly(repeatOne ? 1 : 0));
        _context.Verify(c => c.TryRecommendAsync(_item, default), Times.Exactly(autoplay ? 1 : 0));
        _context.Verify(c => c.ReportLoadFailureAsync(_item), Times.Exactly(reason == PlaybackEndReason.LoadFailed ? 1 : 0));
    }

    [Fact]
    public async Task VoiceChangeDuringAuthorizationPreventsStop()
    {
        var session = await JoinAsync(true);
        ulong channel = 42;
        var result = await Skip.ExecuteAsync(session, () => channel, null, _ =>
        {
            channel = 99;
            return Task.FromResult(true);
        }, _context.Object, default);
        Assert.Equal(PlaybackControlStatus.WrongVoiceChannel, result!.Status);
        _controls.Verify(t => t.StopAsync(session.Player, default), Times.Never);
    }

    [Fact]
    public async Task SuccessfulReloadSelectionDoesNotFallThroughToAnotherTrack()
    {
        var session = await JoinAsync();
        _context.Setup(c => c.ReloadAsync(_item)).ReturnsAsync("replacement");
        await End.ExecuteAsync(session, new(_attempt, 7), PlaybackEndReason.LoadFailed, _context.Object, default);
        _queue.Verify(q => q.ClaimForStartAsync(123, It.IsAny<Guid>(), 7, default), Times.Once);
        _queue.Verify(q => q.ClaimForStartAsync(123, It.IsAny<Guid>(), null, default), Times.Never);
        _context.Verify(c => c.ReportLoadFailureAsync(_item), Times.Never);
        _context.Verify(c => c.TryRecommendAsync(_item, default), Times.Never);
    }

    [Fact]
    public async Task RejectedCompletionDoesNotTriggerEffects()
    {
        var session = await JoinAsync();
        Assert.Null(await End.ExecuteAsync(session, new(Guid.NewGuid(), 7), PlaybackEndReason.Finished, _context.Object, default));
        _context.VerifyNoOtherCalls();
        _queue.Verify(q => q.ClaimForStartAsync(123, It.IsAny<Guid>(), It.IsAny<long?>(), default), Times.Never);
    }

    [Fact]
    public async Task BusyAfterBatchRestartDoesNotAutoplayOrClose()
    {
        var session = await JoinAsync();
        _queue.Setup(q => q.RestartActiveBatchAsync(123, default)).ReturnsAsync(true);
        _queue.SetupSequence(q => q.ClaimForStartAsync(123, It.IsAny<Guid>(), null, default))
            .ReturnsAsync(new QueueClaimResult(QueueClaimStatus.Empty))
            .ReturnsAsync(new QueueClaimResult(QueueClaimStatus.Busy));
        var result = await End.ExecuteAsync(session, new(_attempt, 7), PlaybackEndReason.Finished, _context.Object, default);
        Assert.Equal(PlaybackStartStatus.Busy, result!.Status);
        _context.Verify(c => c.TryRecommendAsync(_item, default), Times.Never);
        _queue.Verify(q => q.CloseBatchIfIdleAsync(123, default), Times.Never);
    }

    [Fact]
    public async Task SkipToRequiresPermissionAndClaimsTheWholeSnapshot()
    {
        var session = await JoinAsync(true);
        var reservation = _sessions.ReserveControl(session, "SkipTo");
        var skipTo = new SkipToQueueItemUseCase(_sessions, _queue.Object, Starter);
        var feedback = _context.Object.Feedback;
        Assert.Null(await skipTo.ExecuteAsync(session, reservation, 1, _ => Task.FromResult(false), feedback, default));
        _queue.VerifyNoOtherCalls();
        _queue.Setup(q => q.GetQueuedItemsAsync(123, default)).ReturnsAsync([
            _item with { Id = 9, State = QueueItemState.Queued }, _item, _item with { Id = 8, State = QueueItemState.Queued }]);
        _queue.Setup(q => q.ClaimForSkipToAsync(123, It.IsAny<Guid>(), 8, new long[] { 9, 8 }, default))
            .ReturnsAsync(new QueueClaimResult(QueueClaimStatus.Busy));
        var result = await skipTo.ExecuteAsync(session, reservation, 2, _ => Task.FromResult(true), feedback, default);
        Assert.Equal(PlaybackStartStatus.Busy, result!.Status);
        _queue.Verify(q => q.GetQueuedItemsAsync(123, default), Times.Once);
        _queue.Verify(q => q.ClaimForSkipToAsync(123, It.IsAny<Guid>(), 8, new long[] { 9, 8 }, default), Times.Once);
        _queue.VerifyNoOtherCalls();
        _sessions.ReleaseControl(reservation);
    }

    [Fact]
    public async Task PreviousUsesTheHistoryOccurrenceAndReleasesControlOnEmpty()
    {
        var session = await JoinAsync(true);
        var previous = new PreviousTrackUseCase(_sessions, _queue.Object, Starter);
        _queue.Setup(q => q.GetPreviousItemAsync(123, default)).ReturnsAsync(_item with
        {
            Id = 6
        });
        var result = await previous.ExecuteAsync(session, _context.Object.Feedback, default);
        Assert.Equal(PlaybackStartStatus.Empty, result.Status);
        _queue.Verify(q => q.ClaimForStartAsync(123, It.IsAny<Guid>(), 6, default), Times.Once);
        _sessions.ReleaseControl(_sessions.ReserveControl(session, "after"));
    }
}
