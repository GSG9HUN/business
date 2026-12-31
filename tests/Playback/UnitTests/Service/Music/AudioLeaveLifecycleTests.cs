using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.Lifecycle.Internal;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.Lifecycle.UseCases;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Playback.Internal;
using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Queue.Models;
using Moq;

namespace MelodiasMario.Playback.Tests.UnitTests.Service.Music;

[Trait("Category", "Unit")]
public sealed class AudioLeaveLifecycleTests
{
    private readonly PlaybackSessionStore<object> _sessions = new(Mock.Of<IPlaybackTransport>());
    private readonly PersistentVoiceGate _gate = new();
    private readonly Mock<IVoiceLifecycleTransport> _transport = new();
    private readonly Mock<IQueueRepository> _queue = new();
    private readonly Mock<IPersistentVoiceRepository> _voice = new();

    private static readonly LeaveResult Settled = new(LeavePhaseState.Succeeded, LeavePhaseState.NotApplicable,
        LeavePhaseState.Succeeded, LeavePhaseState.Succeeded, LeavePhaseState.Succeeded, LeavePhaseState.Succeeded, LeavePhaseState.Succeeded);

    public AudioLeaveLifecycleTests()
    {
        _transport.SetupGet(t => t.LeaveDeadline).Returns(TimeSpan.FromSeconds(2));
        _voice.Setup(v => v.GetTwentyFourSevenSettingsAsync(123, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TwentyFourSevenSettingsRecord(true, 33, 44));
    }

    private Task<PlaybackSession> JoinAsync() => _sessions.JoinAsync(123, () => Task.CompletedTask,
        () => Task.FromResult(new PlayerHandle(123)), _ => Task.CompletedTask, (_, _) => Task.FromResult(Settled));

    private LeaveVoiceChannelUseCase Leave => new(_voice.Object, _queue.Object, _sessions, _transport.Object, _gate);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ExplicitLeaveDisablesBeforeCleanupAndClosesOnlyAfterConfirmedDisconnect(bool confirmed)
    {
        var session = await JoinAsync();
        _sessions.RememberRecoveryChannels(session, 33, 44);
        _sessions.RememberConfirmedVolume(session, 0.7f);
        var order = new List<string>();
        _voice.Setup(v => v.SetTwentyFourSevenSettingsAsync(123, false, null, null, It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("disable")).Returns(Task.CompletedTask);
        _transport.Setup(t => t.CleanupAsync(123, session.Player)).Callback(() => order.Add("cleanup"))
            .ReturnsAsync(confirmed ? Settled : Settled with
            {
                RemoteDisconnected = LeavePhaseState.Unknown
            });
        _queue.Setup(q => q.CloseActiveBatchAsync(123, It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("close")).Returns(Task.CompletedTask);

        var result = await Leave.ExecuteAsync(123, null, default);
        Assert.Equal(confirmed, result!.FullySucceeded);
        Assert.Equal(confirmed ? new[] { "disable", "cleanup", "close" } : ["disable", "cleanup"], order);
        Assert.Null(_sessions.GetRecoveryChannels(123));
        Assert.Null(_sessions.GetConfirmedVolume(123));
        Assert.False(_sessions.IsCurrent(session));
    }

    [Fact]
    public async Task EmptyRoomMustRemainEmptyForFiveMinutesInOneGeneration()
    {
        var clock = new Mock<TimeProvider>();
        clock.SetupGet(c => c.TimestampFrequency).Returns(1L);
        long now = 0;
        clock.Setup(c => c.GetTimestamp()).Returns(() => now);
        var countdown = new EmptyChannelCountdown(clock.Object);
        Assert.False(countdown.IsDue(123, 1));
        now = 299;
        Assert.False(countdown.IsDue(123, 1));
        now++;
        Assert.True(countdown.IsDue(123, 1));
        Assert.False(countdown.IsDue(123, 2));
        now += 300;
        Assert.True(countdown.StillDue(123, 2));
        countdown.Cancel(123);
        Assert.False(countdown.StillDue(123, 2));

        Assert.Null(await Leave.ExecuteAsync(123, _ => Task.FromResult(true), default));
        _voice.Setup(v => v.GetTwentyFourSevenSettingsAsync(123, default)).ReturnsAsync(new TwentyFourSevenSettingsRecord(false, 33, 44));
        Assert.Null(await Leave.ExecuteAsync(123, _ => Task.FromResult(countdown.StillDue(123, 2)), default));
        _voice.Verify(v => v.SetTwentyFourSevenSettingsAsync(123, false, null, null, It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task PersistentVoiceRequiresMatchingJoinAndRecoveryUsesSavedChannelsWithoutWaitingMusic()
    {
        var set = new SetPersistentVoiceUseCase(_voice.Object, _gate);
        Assert.Null(await set.ExecuteAsync(123, true, null, 44, null, default));
        Assert.Null(await set.ExecuteAsync(123, true, 33, 44, _ => Task.FromResult<ulong?>(99), default));
        _voice.VerifyNoOtherCalls();
        var result = await set.ExecuteAsync(123, true, 33, 44, _ => Task.FromResult<ulong?>(33), default);
        Assert.Equal(new TwentyFourSevenSettingsRecord(true, 33, 44), result);
        _voice.Verify(v => v.SetTwentyFourSevenSettingsAsync(123, true, 33, 44, default), Times.Once);

        var recover = new RecoverPersistentVoiceUseCase(
            _gate,
            _voice.Object,
            _sessions,
            _queue.Object,
            new VoiceRecoveryCache(TimeProvider.System)
        );
        var calls = 0;
        await recover.ExecuteAsync(123, _ => throw new InvalidOperationException(), async (target, token) =>
        {
            Assert.Equal(new VoiceRecoveryDestination(33, 44, true), target);
            calls++;
            await recover.ExecuteAsync(123, _ => throw new InvalidOperationException(),
                (_, _) => throw new InvalidOperationException("Duplicate recovery"), null, token);
        }, null, default);
        Assert.Equal(1, calls);
        _queue.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task NoRecoveryWithoutPersistentModeOrRememberedMusic()
    {
        _voice.Setup(v => v.GetTwentyFourSevenSettingsAsync(123, default)).ReturnsAsync(new TwentyFourSevenSettingsRecord(false, 33, 44));
        var recover = new RecoverPersistentVoiceUseCase(
            _gate,
            _voice.Object,
            _sessions,
            _queue.Object,
            new VoiceRecoveryCache(TimeProvider.System)
        );
        await recover.ExecuteAsync(123, _ => throw new InvalidOperationException(), (target, _) =>
        {
            Assert.Null(target);
            return Task.CompletedTask;
        }, null, default);
        _queue.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task LostRegistryEntryCleansCapturedPlayerAndPreservesAudio()
    {
        var session = await JoinAsync();
        _sessions.RememberConfirmedVolume(session, 0.7f);
        _transport.Setup(t => t.CleanupAsync(123, session.Player)).ReturnsAsync(Settled);
        await new CleanupDisconnectedPlayerUseCase(_sessions, _transport.Object).ExecuteAsync(123, default);
        Assert.False(_sessions.IsCurrent(session));
        Assert.Equal(0.7f, _sessions.GetConfirmedVolume(123));
        _transport.Verify(t => t.CleanupAsync(123, session.Player), Times.Once);
    }

    [Fact]
    public async Task PendingStartNeedsBoundNodeEvidenceBeforeRelease()
    {
        var attempt = Guid.NewGuid();
        _queue.Setup(q => q.GetPendingStartsAsync(123, default))
            .ReturnsAsync([new PendingPlaybackStart(123, 5, attempt, "node", "session", false)]);
        _transport.SetupSequence(t => t.IsSessionGoneAsync("node", "session", default)).ReturnsAsync(false).ReturnsAsync(true);
        var recover = new RecoverPlaybackUseCase(_sessions, _transport.Object, _queue.Object);
        Assert.False(await recover.ExecuteAsync(123, default));
        _queue.Verify(q => q.ResolveDisconnectedStartAsync(123, 5, attempt, default), Times.Never);
        _queue.Setup(q => q.ResolveDisconnectedStartAsync(123, 5, attempt, default)).ReturnsAsync(true);
        Assert.True(await recover.ExecuteAsync(123, default));
        _queue.Verify(q => q.ResolveDisconnectedStartAsync(123, 5, attempt, default), Times.Once);
    }

    [Fact]
    public async Task JoinSubscribesBeforeClaimAndNeverRestartsAnActivePlayer()
    {
        var session = await JoinAsync();
        var tracks = new Mock<ITrackStartTransport>();
        var starter = new TrackStarter(_sessions, _queue.Object, tracks.Object, Mock.Of<ITrackStartRecovery>());
        var join = new JoinVoiceChannelUseCase(_sessions, tracks.Object, starter);
        var events = new List<string>();
        tracks.SetupSequence(t => t.HasCurrentTrack(session)).Returns(true).Returns(false);
        _queue.Setup(q => q.ClaimForStartAsync(123, It.IsAny<Guid>(), null, default))
            .Callback(() => events.Add("claim")).ReturnsAsync(new QueueClaimResult(QueueClaimStatus.Empty));
        Task<PlaybackStartResult> RunAsync() => join.ExecuteAsync(123, _ => Task.FromResult<PlaybackSession?>(session),
            _ => events.Add("subscribe"), _ => Mock.Of<IPlaybackFeedback>(), default);
        Assert.Equal(PlaybackStartStatus.Busy, (await RunAsync()).Status);
        Assert.Equal(PlaybackStartStatus.Empty, (await RunAsync()).Status);
        Assert.Equal(["subscribe", "subscribe", "claim"], events);
    }

    [Fact]
    public async Task GatewayRecoveryIsLimitedToTheRememberedSessionAndSkipsPersistentGuilds()
    {
        var session = await JoinAsync();
        var gateway = new Mock<IDiscordVoiceTransport>();
        gateway.SetupGet(g => g.JoinDeadline).Returns(TimeSpan.FromSeconds(2));
        gateway.Setup(g => g.GetSessionId(session.Player)).Returns("node");
        gateway.Setup(g => g.IsRegisteredAsync(session, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        gateway.SetupSequence(g => g.RefreshAsync(session.Player, It.IsAny<CancellationToken>())).ReturnsAsync(false).ReturnsAsync(true);
        var recovery = new DiscordPlaybackRecoveryService(gateway.Object, _sessions, _sessions, _voice.Object, TimeProvider.System);
        recovery.Remember(session, 33);
        await recovery.OnSessionCreatedAsync([123]);
        gateway.Verify(g => g.RefreshAsync(session.Player, It.IsAny<CancellationToken>()), Times.Never);
        _voice.Setup(v => v.GetTwentyFourSevenSettingsAsync(123, It.IsAny<CancellationToken>())).ReturnsAsync(new TwentyFourSevenSettingsRecord(false, 33, 44));
        await recovery.OnBotVoiceStateUpdatedAsync(123, null);
        gateway.Verify(g => g.SendVoiceUpdateAsync(session, 33, It.IsAny<CancellationToken>()), Times.Never);
        await recovery.OnSessionCreatedAsync([123]);
        gateway.Verify(g => g.SendVoiceUpdateAsync(session, 33, It.IsAny<CancellationToken>()), Times.Once);
        gateway.Verify(g => g.ReportFailure(123, It.IsAny<Exception>()), Times.Never);
    }
}
