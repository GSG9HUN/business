using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Playback.Internal;
using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Queue.Models;
using MelodiasMario.Playback.Core.Queue.UseCases;
using Moq;

namespace MelodiasMario.Playback.Tests.UnitTests.Service.Music;

[Trait("Category", "Unit")]
public sealed class TrackStarterTests
{
    private readonly PlaybackSessionStore<object> _sessions = new(Mock.Of<IPlaybackTransport>());
    private readonly Mock<IQueueRepository> _queue = new(MockBehavior.Strict);
    private readonly Mock<ITrackStartTransport> _transport = new(MockBehavior.Strict);
    private readonly Mock<ITrackStartRecovery> _recovery = new(MockBehavior.Strict);
    private readonly IPlaybackFeedback _feedback = Mock.Of<IPlaybackFeedback>();
    private readonly Guid _operation = Guid.NewGuid();
    private readonly List<string> _steps = [];

    private TrackStarter Starter => new(_sessions, _queue.Object, _transport.Object, _recovery.Object);

    private async Task<PlaybackSession> JoinAsync()
    {
        var session = await _sessions.JoinAsync(123, () => Task.CompletedTask, () => Task.FromResult(new PlayerHandle(123)),
            _ => Task.CompletedTask, (_, _) => throw new InvalidOperationException());
        var row = new QueueItemRecord(7, 123, 0, "source", null, null, null, QueueItemState.Starting, null, null,
            DateTimeOffset.UtcNow, null, null);
        _queue.Setup(q => q.ClaimForStartAsync(123, _operation, null, It.IsAny<CancellationToken>()))
            .Callback(() => _steps.Add("claim")).ReturnsAsync(new QueueClaimResult(QueueClaimStatus.Claimed, new(_operation, row)));
        _queue.Setup(q => q.BindStartNodeAsync(123, 7, _operation, "node", "session", It.IsAny<CancellationToken>()))
            .Callback(() => _steps.Add("bind")).ReturnsAsync(true);
        return session;
    }

    [Theory]
    [InlineData(true, true, PlaybackStartStatus.Started)]
    [InlineData(true, false, PlaybackStartStatus.StartedStatePending)]
    [InlineData(false, false, PlaybackStartStatus.Unknown)]
    public async Task LateTransportOutcomeIsProbedOnceAndNeverReplayed(bool confirmed, bool committed, PlaybackStartStatus status)
    {
        var session = await JoinAsync();
        using var caller = new CancellationTokenSource();
        var prepared = new PreparedTrack("node", "session", "encoded", "previous", () => true, token =>
        {
            _steps.Add("play");
            caller.Cancel();
            return Task.FromCanceled(token);
        });
        _transport.Setup(t => t.PrepareAsync(session, "source", null, caller.Token)).ReturnsAsync(prepared);
        var request = new TrackStartRequest(session, _operation, PlaybackStartReason.JoinQueue);
        _recovery.Setup(r => r.TryConfirmAsync(request, It.IsAny<ControlReservation>(), 7, prepared))
            .Callback(() => _steps.Add("probe")).ReturnsAsync(confirmed);
        if (confirmed)
        {
            _recovery.Setup(r => r.CommitAsync(request, 7, "source")).Callback(() => _steps.Add("commit")).ReturnsAsync(committed);
        }

        var result = await Starter.StartAsync(request, _feedback, caller.Token);

        Assert.Equal(new PlaybackStartResult(status, _operation, 7), result);
        Assert.Equal(confirmed ? new[] { "claim", "bind", "play", "probe", "commit" } : ["claim", "bind", "play", "probe"], _steps);
        Assert.Equal(confirmed ? _operation : (Guid?)null, _sessions.GetReadyAttemptId(session));
        _queue.Verify(q => q.ReleaseStartAsync(123, 7, _operation, It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
        _recovery.VerifyAll();
    }

    [Theory]
    [InlineData(true, PlaybackStartStatus.Superseded)]
    [InlineData(false, PlaybackStartStatus.Unknown)]
    public async Task ChangedNodeReleasesOnlyBeforeDispatch(bool released, PlaybackStartStatus expected)
    {
        var session = await JoinAsync();
        var prepared = new PreparedTrack("node", "session", "encoded", null, () => false, _ => throw new InvalidOperationException());
        _transport.Setup(t => t.PrepareAsync(session, "source", null, default)).ReturnsAsync(prepared);
        _queue.Setup(q => q.ReleaseStartAsync(123, 7, _operation, false, default))
            .Callback(() => _steps.Add("release")).ReturnsAsync(released);

        var result = await Starter.StartAsync(new(session, _operation, PlaybackStartReason.QueueNext), _feedback, default);

        Assert.Equal(expected, result.Status);
        Assert.Equal(["claim", "bind", "release"], _steps);
        _recovery.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task IdlePriorityUsesOneOperationAndOneReservationAcrossEnqueueAndStart()
    {
        var session = await JoinAsync();
        QueueItemToEnqueue[] batch = [new("source", null, null, null)];
        _queue.Setup(q => q.EnqueueNextAsync(123, batch, default)).Callback(() => _steps.Add("priority")).Returns(Task.CompletedTask);
        _transport.Setup(t => t.HasCurrentTrack(session)).Returns(false);
        var track = new PreparedTrack("node", "session", "encoded", null, () => true, _ =>
        {
            _steps.Add("play");
            return Task.CompletedTask;
        });
        _transport.Setup(t => t.PrepareAsync(session, "source", null, default)).ReturnsAsync(track);
        _recovery.Setup(r => r.CommitAsync(It.Is<TrackStartRequest>(request => request.Reservation != null
            && request.OperationId == _operation && request.Reason == PlaybackStartReason.QueueNext), 7, "source"))
            .Callback(() => _steps.Add("commit")).ReturnsAsync(true);
        var writer = new PlaybackQueueWriter(_sessions, new AddToQueueUseCase(_queue.Object), _transport.Object, Starter);

        var result = await writer.EnqueueAsync(session, _operation, batch, true, _feedback, default);

        Assert.Equal(new PlaybackStartResult(PlaybackStartStatus.Started, _operation, 7), result);
        Assert.Equal(["priority", "claim", "bind", "play", "commit"], _steps);
        _recovery.VerifyAll();
        Assert.Equal(_operation, _sessions.GetReadyAttemptId(session));
        _sessions.ReleaseControl(_sessions.ReserveControl(session, "after"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PreparationFailureSkipsOnlyCorruptStoredTracks(bool corrupt)
    {
        var session = await JoinAsync();
        Exception error = corrupt ? new InvalidTrackEncodingException(new FormatException()) : new TimeoutException();
        _transport.Setup(t => t.PrepareAsync(session, "source", null, default)).ThrowsAsync(error);
        _queue.Setup(q => q.ReleaseStartAsync(123, 7, _operation, corrupt, default)).ReturnsAsync(true);

        var result = await Starter.StartAsync(new(session, _operation, PlaybackStartReason.First), _feedback, default);

        Assert.Equal(PlaybackStartStatus.NotStarted, result.Status);
        _queue.Verify(q => q.ReleaseStartAsync(123, 7, _operation, corrupt, default), Times.Once);
        Assert.Equal(["claim"], _steps);
        _recovery.VerifyNoOtherCalls();
        _sessions.ReleaseControl(_sessions.ReserveControl(session, "after"));
    }

    [Fact]
    public async Task BusyStartKeepsInheritedReservationAndNeverDispatches()
    {
        var session = await JoinAsync();
        var reservation = _sessions.ReserveControl(session, "SkipTo");
        long[] ids = [2, 7];
        _queue.Setup(q => q.ClaimForSkipToAsync(123, _operation, 7, ids, default)).ReturnsAsync(new QueueClaimResult(QueueClaimStatus.Busy));
        var request = new TrackStartRequest(session, _operation, PlaybackStartReason.SkipTo, 7, Reservation: reservation, ExpectedIds: ids);
        var result = await Starter.StartAsync(request, _feedback, default);
        Assert.Equal(PlaybackStartStatus.Busy, result.Status);
        _sessions.ValidateControl(session, reservation);
        _sessions.ReleaseControl(reservation);
        _transport.VerifyNoOtherCalls();
    }
}
