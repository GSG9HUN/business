using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Playback.UseCases;
using Moq;

namespace MelodiasMario.Playback.Tests.UnitTests.Service.Music;

[Trait("Category", "Unit")]
public sealed class PlaybackControlUseCaseTests
{
    private readonly PlaybackControlFixture _playback = new();

    [Fact]
    public async Task ReadOnlyQueriesDoNotValidateVoiceOrReserveOrWrite()
    {
        var session = await _playback.JoinAsync();
        var held = _playback.Sessions.ReserveControl(session, "other");
        var getCurrentTrackUseCase = new GetCurrentTrackUseCase(_playback.Sessions, _playback.Transport.Object);
        var getVolumeUseCase = new GetVolumeUseCase(_playback.Sessions, _playback.Transport.Object);

        var current = await getCurrentTrackUseCase.ExecuteAsync(7);
        var volume = await getVolumeUseCase.ExecuteAsync(7);

        Assert.Equal(PlaybackControlStatus.Information, current.Status);
        Assert.Equal(_playback.Track, current.Track);
        Assert.Equal(75.5f, volume.VolumePercent);
        _playback.Sessions.ValidateControl(session, held);
        _playback.Sessions.ReleaseControl(held);
        _playback.Validator.VerifyNoOtherCalls();
        _playback.Persistence.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DisconnectedReadsHaveDistinctOutcomes()
    {
        var getCurrentTrackUseCase = new GetCurrentTrackUseCase(_playback.Sessions, _playback.Transport.Object);
        var getVolumeUseCase = new GetVolumeUseCase(_playback.Sessions, _playback.Transport.Object);

        Assert.Equal(PlaybackControlStatus.NoTrack, (await getCurrentTrackUseCase.ExecuteAsync(7)).Status);
        Assert.Equal(PlaybackControlStatus.Disconnected, (await getVolumeUseCase.ExecuteAsync(7)).Status);
        _playback.Transport.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PauseAndResumeSaveAcknowledgedPositionAndReleaseControl(bool paused)
    {
        var session = await _playback.JoinAsync();
        var updated = _playback.Track with
        {
            Position = TimeSpan.FromSeconds(19)
        };
        _playback.Transport.Setup(t => t.SetPausedAsync(_playback.Player, paused, default))
            .Callback(() => _playback.Transport.Setup(t => t.ReadTrack(_playback.Player)).Returns(updated))
            .Returns(ValueTask.CompletedTask);

        var result = await ChangePauseStateAsync(paused);

        Assert.Equal(PlaybackControlStatus.Applied, result.Status);
        Assert.Equal(updated, result.Track);
        _playback.Persistence.Verify(p => p.SavePositionAsync(7, updated.Position, paused, default), Times.Once);
        var next = _playback.Sessions.ReserveControl(session, "next");
        _playback.Sessions.ReleaseControl(next);
    }

    [Fact]
    public async Task WrongChannelOrGuildRejectsAllMutationsBeforeDispatch()
    {
        await _playback.JoinAsync();
        var pausePlaybackUseCase = new PausePlaybackUseCase(_playback.Executor);
        var resumePlaybackUseCase = new ResumePlaybackUseCase(_playback.Executor);
        var setVolumeUseCase = new SetVolumeUseCase(_playback.Executor);
        var wrongChannel = _playback.Target with
        {
            VoiceChannelId = 99
        };

        var pause = await pausePlaybackUseCase.ExecuteAsync(wrongChannel);
        var resume = await resumePlaybackUseCase.ExecuteAsync(_playback.Target with
        {
            VoiceGuildId = 99
        });
        var volume = await setVolumeUseCase.ExecuteAsync(wrongChannel, "80");

        Assert.Equal(PlaybackControlStatus.WrongVoiceChannel, pause.Status);
        Assert.Equal(PlaybackControlStatus.WrongVoiceChannel, resume.Status);
        Assert.Equal(PlaybackControlStatus.WrongVoiceChannel, volume.Status);
        _playback.Validator.VerifyNoOtherCalls();
        _playback.Persistence.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task MissingTrackReleasesReservationWithoutSendingControl(bool paused)
    {
        var session = await _playback.JoinAsync();
        _playback.Transport.Setup(t => t.ReadTrack(_playback.Player)).Returns((CurrentTrackSnapshot?)null);

        var result = await ChangePauseStateAsync(paused);

        Assert.Equal(PlaybackControlStatus.NoTrack, result.Status);
        _playback.Transport.Verify(t => t.SetPausedAsync(_playback.Player, paused, default), Times.Never);
        _playback.Persistence.VerifyNoOtherCalls();
        var next = _playback.Sessions.ReserveControl(session, "next");
        _playback.Sessions.ReleaseControl(next);
    }

    [Fact]
    public async Task ActiveReservationRejectsCompetingWrite()
    {
        var session = await _playback.JoinAsync();
        var held = _playback.Sessions.ReserveControl(session, "first");
        var setVolumeUseCase = new SetVolumeUseCase(_playback.Executor);

        var result = await setVolumeUseCase.ExecuteAsync(_playback.Target, "80");

        Assert.Equal(PlaybackControlStatus.Busy, result.Status);
        _playback.Sessions.ValidateControl(session, held);
        _playback.Sessions.ReleaseControl(held);
        _playback.Transport.Verify(t => t.TrySetVolumeAsync(_playback.Player, It.IsAny<float>(), default), Times.Never);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("201")]
    [InlineData("5.5")]
    [InlineData("+5")]
    [InlineData(" 35 ")]
    [InlineData("2147483648")]
    public async Task InvalidVolumeRejectedBeforePlayerLookup(string value)
    {
        var setVolumeUseCase = new SetVolumeUseCase(_playback.Executor);

        var result = await setVolumeUseCase.ExecuteAsync(_playback.Target, value);

        Assert.Equal(PlaybackControlStatus.InvalidVolume, result.Status);
        _playback.Transport.VerifyNoOtherCalls();
        _playback.Persistence.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    [InlineData(200)]
    public async Task VolumeAllowsEndpointsAndDoesNotRequireTrack(int percent)
    {
        await _playback.JoinAsync();
        var setVolumeUseCase = new SetVolumeUseCase(_playback.Executor);

        var result = await setVolumeUseCase.ExecuteAsync(_playback.Target,
            percent.ToString(System.Globalization.CultureInfo.InvariantCulture));

        Assert.Equal(PlaybackControlStatus.Applied, result.Status);
        Assert.Equal(percent / 100f, _playback.Sessions.GetConfirmedVolume(7));
        _playback.Transport.Verify(t => t.ReadTrack(_playback.Player), Times.Never);
        _playback.Transport.Verify(t => t.TrySetVolumeAsync(_playback.Player, percent / 100f, default), Times.Once);
        _playback.Persistence.Verify(p => p.SaveVolumeAsync(7, percent, default), Times.Once);
    }

    [Fact]
    public async Task AcknowledgedVolumeSurvivesPersistenceFailureWithoutRetry()
    {
        await _playback.JoinAsync();
        _playback.Persistence.Setup(p => p.SaveVolumeAsync(7, 120, default)).ThrowsAsync(new IOException());
        var setVolumeUseCase = new SetVolumeUseCase(_playback.Executor);

        var result = await setVolumeUseCase.ExecuteAsync(_playback.Target, "120");

        Assert.Equal(PlaybackControlStatus.PersistencePending, result.Status);
        Assert.Equal(1.2f, _playback.Sessions.GetConfirmedVolume(7));
        _playback.Transport.Verify(t => t.TrySetVolumeAsync(_playback.Player, 1.2f, default), Times.Once);
    }

    [Fact]
    public async Task UnconfirmedVolumeNeverWritesOrUpdatesRecovery()
    {
        await _playback.JoinAsync();
        _playback.Transport.Setup(t => t.TrySetVolumeAsync(_playback.Player, 0.8f, default))
            .ThrowsAsync(new TimeoutException());
        var setVolumeUseCase = new SetVolumeUseCase(_playback.Executor);

        var result = await setVolumeUseCase.ExecuteAsync(_playback.Target, "80");

        Assert.Equal(PlaybackControlStatus.OutcomeUnknown, result.Status);
        Assert.Null(_playback.Sessions.GetConfirmedVolume(7));
        _playback.Persistence.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task TrackReplacedWhilePausingCannotUpdateNewTrack()
    {
        await _playback.JoinAsync();
        _playback.Transport.SetupSequence(t => t.ReadTrack(_playback.Player))
            .Returns(_playback.Track).Returns(_playback.Track with
            {
                Identity = Guid.NewGuid()
            });

        var result = await ChangePauseStateAsync(true);

        Assert.Equal(PlaybackControlStatus.Superseded, result.Status);
        _playback.Persistence.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CancelledTransportReleasesControlWithoutPersistence()
    {
        var session = await _playback.JoinAsync();
        using var source = new CancellationTokenSource();
        _playback.Transport.Setup(t => t.SetPausedAsync(_playback.Player, true, source.Token))
            .Callback(() => source.Cancel()).Throws(new OperationCanceledException(source.Token));
        var pausePlaybackUseCase = new PausePlaybackUseCase(_playback.Executor);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            pausePlaybackUseCase.ExecuteAsync(_playback.Target, source.Token));

        _playback.Persistence.VerifyNoOtherCalls();
        var held = _playback.Sessions.ReserveControl(session, "next");
        _playback.Sessions.ReleaseControl(held);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AcknowledgedPauseOrResumeWithStorageErrorIsPending(bool paused)
    {
        await _playback.JoinAsync();
        _playback.Persistence.Setup(p => p.SavePositionAsync(7, _playback.Track.Position, paused, default))
            .ThrowsAsync(new IOException());

        var result = await ChangePauseStateAsync(paused);

        Assert.Equal(PlaybackControlStatus.PersistencePending, result.Status);
        _playback.Transport.Verify(t => t.SetPausedAsync(_playback.Player, paused, default), Times.Once);
    }

    [Fact]
    public async Task TrackReplacedWhileWaitingForDatabaseCannotBeOverwritten()
    {
        var session = await _playback.JoinAsync();
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var earlier = _playback.Sessions.MutateAsync(session, () => gate.Task);
        var pausing = ChangePauseStateAsync(true);
        Assert.False(pausing.IsCompleted);

        _playback.Transport.Setup(t => t.ReadTrack(_playback.Player))
            .Returns(_playback.Track with
            {
                Identity = Guid.NewGuid()
            });
        gate.SetResult(true);
        await earlier;
        var result = await pausing.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(PlaybackControlStatus.Superseded, result.Status);
        _playback.Persistence.VerifyNoOtherCalls();
    }

    private Task<PlaybackControlOutcome> ChangePauseStateAsync(bool paused) =>
        paused
            ? new PausePlaybackUseCase(_playback.Executor).ExecuteAsync(_playback.Target)
            : new ResumePlaybackUseCase(_playback.Executor).ExecuteAsync(_playback.Target);
}
