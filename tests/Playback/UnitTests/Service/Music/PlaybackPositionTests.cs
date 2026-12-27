using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Playback.UseCases;
using Moq;

namespace MelodiasMario.Playback.Tests.UnitTests.Service.Music;

[Trait("Category", "Unit")]
public sealed class PlaybackPositionTests
{
    private readonly PlaybackControlFixture _playback = new();

    [Theory]
    [InlineData("0", 0)]
    [InlineData("42", 42)]
    [InlineData("2:59", 179)]
    [InlineData("01:02:03", 3723)]
    public async Task SeekAcceptsAbsoluteSecondsAndTimestamps(string input, int seconds)
    {
        await _playback.StartAsync();
        _playback.Transport.Setup(t => t.ReadTrack(_playback.Player))
            .Returns(_playback.Track with
            {
                Duration = TimeSpan.FromHours(2)
            });
        var seekPlaybackUseCase = new SeekPlaybackUseCase(_playback.Positions);

        var result = await seekPlaybackUseCase.ExecuteAsync(_playback.Target, input);

        Assert.Equal(PlaybackControlStatus.Applied, result.Status);
        Assert.False(result.WasClamped);
        Assert.Equal(TimeSpan.FromSeconds(seconds), result.Track?.Position);
        _playback.Transport.Verify(t => t.SeekAsync(_playback.Player, TimeSpan.FromSeconds(seconds), default), Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1:")]
    [InlineData(":01")]
    [InlineData("0:60")]
    [InlineData("1:60:00")]
    [InlineData("1:02:03:04")]
    [InlineData("1.5")]
    [InlineData(" 15")]
    [InlineData("-15")]
    [InlineData("+15")]
    [InlineData("2147483648")]
    [InlineData("596524:00:00")]
    public async Task MalformedOrOverflowingTimesFailBeforeVoiceLookup(string input)
    {
        var seekPlaybackUseCase = new SeekPlaybackUseCase(_playback.Positions);

        var result = await seekPlaybackUseCase.ExecuteAsync(_playback.Target, input);

        Assert.Equal(PlaybackControlStatus.InvalidPosition, result.Status);
        _playback.Transport.VerifyNoOtherCalls();
        _playback.Validator.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("180")]
    [InlineData("03:01")]
    [InlineData("2147483647")]
    public async Task AbsoluteSeekAtOrAfterEndDoesNotClamp(string input)
    {
        await _playback.StartAsync();
        var seekPlaybackUseCase = new SeekPlaybackUseCase(_playback.Positions);

        var result = await seekPlaybackUseCase.ExecuteAsync(_playback.Target, input);

        Assert.Equal(PlaybackControlStatus.PositionOutsideTrack, result.Status);
        VerifyNoSeek();
    }

    [Theory]
    [InlineData(true, "10", 25000, false)]
    [InlineData(false, "5", 10000, false)]
    [InlineData(false, "15", 0, false)]
    [InlineData(false, "16", 0, true)]
    [InlineData(true, "165", 179999, true)]
    [InlineData(true, "2147483647", 179999, true)]
    public async Task RelativeMoveUsesBoundedTargetForBothPlayerAndStorage(
        bool forward, string seconds, int milliseconds, bool clamped)
    {
        await _playback.StartAsync();
        var position = TimeSpan.FromMilliseconds(milliseconds);

        var result = await MoveAsync(forward, seconds);

        Assert.Equal(PlaybackControlStatus.Applied, result.Status);
        Assert.Equal(clamped, result.WasClamped);
        _playback.Transport.Verify(t => t.SeekAsync(_playback.Player, position, default), Times.Once);
        _playback.Persistence.Verify(p => p.SaveSeekAsync(7, position, false, default), Times.Once);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RelativeMovesRejectTimestampSyntax(bool forward)
    {
        var result = await MoveAsync(forward, "1:30");

        Assert.Equal(PlaybackControlStatus.InvalidPosition, result.Status);
        _playback.Transport.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SubmillisecondTrackCannotSeekPastTheStart()
    {
        await _playback.StartAsync();
        _playback.Transport.Setup(t => t.ReadTrack(_playback.Player))
            .Returns(_playback.Track with
            {
                Position = TimeSpan.Zero,
                Duration = TimeSpan.FromTicks(1)
            });

        var result = await MoveAsync(true, "1");

        Assert.True(result.WasClamped);
        Assert.Equal(TimeSpan.Zero, result.Track?.Position);
    }

    [Fact]
    public async Task RestartSeeksToZeroWithoutReplacingTheOccurrence()
    {
        var session = await _playback.StartAsync();
        var before = _playback.Sessions.GetReadyOccurrence(session);
        var restartPlaybackUseCase = new RestartPlaybackUseCase(_playback.Positions);

        var result = await restartPlaybackUseCase.ExecuteAsync(_playback.Target);

        Assert.Equal(PlaybackControlStatus.Applied, result.Status);
        Assert.False(result.WasClamped);
        Assert.Equal(before, _playback.Sessions.GetReadyOccurrence(session));
        _playback.Transport.Verify(t => t.SeekAsync(_playback.Player, TimeSpan.Zero, default), Times.Once);
        _playback.Persistence.Verify(p => p.SaveRestartAsync(7, false, default), Times.Once);
        _playback.Persistence.Verify(p => p.SaveSeekAsync(It.IsAny<ulong>(), It.IsAny<TimeSpan>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task MissingTrackReturnsNoTrackBeforeCheckingQueueReadiness()
    {
        await _playback.JoinAsync();
        _playback.Transport.Setup(t => t.ReadTrack(_playback.Player)).Returns((CurrentTrackSnapshot?)null);

        var result = await MoveAsync(true, "5");

        Assert.Equal(PlaybackControlStatus.NoTrack, result.Status);
        VerifyNoSeek();
    }

    [Fact]
    public async Task WrongVoiceChannelCannotRestartTheTrack()
    {
        await _playback.StartAsync();
        var restartPlaybackUseCase = new RestartPlaybackUseCase(_playback.Positions);

        var result = await restartPlaybackUseCase.ExecuteAsync(_playback.Target with
        {
            VoiceChannelId = 99
        });

        Assert.Equal(PlaybackControlStatus.WrongVoiceChannel, result.Status);
        VerifyNoSeek();
    }

    [Fact]
    public async Task PendingFiltersBlockAnyPositionChange()
    {
        var session = await _playback.StartAsync();
        _playback.Sessions.BeginFilterChange(session, "pending");

        var result = await MoveAsync(true, "5");

        Assert.Equal(PlaybackControlStatus.FilterChangePending, result.Status);
        VerifyNoSeek();
    }

    [Fact]
    public async Task MissingReadyAttemptIsBusy()
    {
        await _playback.JoinAsync();

        var result = await MoveAsync(true, "5");

        Assert.Equal(PlaybackControlStatus.Busy, result.Status);
        VerifyNoSeek();
    }

    [Fact]
    public async Task ZeroDurationTrackCannotRestart()
    {
        await _playback.StartAsync();
        _playback.Transport.Setup(t => t.ReadTrack(_playback.Player))
            .Returns(_playback.Track with
            {
                Duration = TimeSpan.Zero
            });
        var restartPlaybackUseCase = new RestartPlaybackUseCase(_playback.Positions);

        var result = await restartPlaybackUseCase.ExecuteAsync(_playback.Target);

        Assert.Equal(PlaybackControlStatus.TrackNotSeekable, result.Status);
        VerifyNoSeek();
    }

    [Fact]
    public async Task TrackEndDuringTransportCannotWriteAStalePosition()
    {
        var session = await _playback.StartAsync();
        _playback.Transport.Setup(t => t.SeekAsync(_playback.Player, It.IsAny<TimeSpan>(), default))
            .Callback(() => _playback.Sessions.OnTrackEnded(session, "track", (_, _) => Task.CompletedTask))
            .Returns(ValueTask.CompletedTask);

        var result = await MoveAsync(true, "10");

        Assert.Equal(PlaybackControlStatus.Superseded, result.Status);
        _playback.Persistence.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task FilterChangeWhileWaitingForStorageInvalidatesTheWrite()
    {
        var session = await _playback.StartAsync();
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var earlier = _playback.Sessions.MutateAsync(session, () => gate.Task);
        var move = MoveAsync(true, "5");
        Assert.False(move.IsCompleted);

        _playback.Sessions.BeginFilterChange(session, "pending");
        gate.SetResult(true);
        await earlier;
        var result = await move.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(PlaybackControlStatus.Superseded, result.Status);
        _playback.Persistence.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CancellationDuringSeekReleasesReservationAndSkipsStorage()
    {
        var session = await _playback.StartAsync();
        using var source = new CancellationTokenSource();
        _playback.Transport.Setup(t => t.SeekAsync(_playback.Player, TimeSpan.Zero, source.Token))
            .Callback(() => source.Cancel()).Throws(new OperationCanceledException(source.Token));
        var restartPlaybackUseCase = new RestartPlaybackUseCase(_playback.Positions);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            restartPlaybackUseCase.ExecuteAsync(_playback.Target, source.Token));

        _playback.Persistence.VerifyNoOtherCalls();
        var next = _playback.Sessions.ReserveControl(session, "next");
        _playback.Sessions.ReleaseControl(next);
    }

    [Fact]
    public async Task AcknowledgedSeekWithFailedStorageDoesNotRepeatTransport()
    {
        await _playback.StartAsync();
        _playback.Persistence.Setup(p => p.SaveSeekAsync(7, TimeSpan.FromSeconds(25), false, default))
            .ThrowsAsync(new IOException());

        var result = await MoveAsync(true, "10");

        Assert.Equal(PlaybackControlStatus.PersistencePending, result.Status);
        _playback.Transport.Verify(t => t.SeekAsync(_playback.Player, TimeSpan.FromSeconds(25), default), Times.Once);
    }

    private Task<PlaybackControlOutcome> MoveAsync(bool forward, string seconds) =>
        forward
            ? new ForwardPlaybackUseCase(_playback.Positions).ExecuteAsync(_playback.Target, seconds)
            : new RewindPlaybackUseCase(_playback.Positions).ExecuteAsync(_playback.Target, seconds);

    private void VerifyNoSeek()
    {
        _playback.Transport.Verify(t => t.SeekAsync(_playback.Player, It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _playback.Persistence.VerifyNoOtherCalls();
    }
}
