using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Playback.Internal;
using Moq;

namespace MelodiasMario.Playback.Tests.UnitTests.Service.Music;

internal sealed class PlaybackControlFixture
{
    internal PlaybackControlTarget Target { get; } = new(7, 7, 12);
    internal PlayerHandle Player { get; } = new(7);
    internal PlaybackSessionStore<string> Sessions
    {
        get;
    }
    internal Mock<IPlaybackSessionValidator> Validator { get; } = new();
    internal Mock<IPlaybackControlTransport> Transport { get; } = new();
    internal Mock<IPlaybackControlPersistence> Persistence { get; } = new();
    internal CurrentTrackSnapshot Track
    {
        get;
    } = new(Guid.NewGuid(), "Artist", "Title",
        TimeSpan.FromSeconds(15), TimeSpan.FromMinutes(3), false, 75.5f)
    {
        IsSeekable = true
    };
    internal PlaybackPositionController Positions
    {
        get;
    }
    internal SessionBoundPlaybackExecutor Executor
    {
        get;
    }

    internal PlaybackControlFixture()
    {
        var playbackTransport = new Mock<IPlaybackTransport>();
        playbackTransport.Setup(t => t.GetCurrentTrack(Player)).Returns("track");
        playbackTransport.Setup(t => t.MatchesTrackIdentity("track", "track")).Returns(true);
        Sessions = new PlaybackSessionStore<string>(playbackTransport.Object);
        Validator.Setup(v => v.ValidateExistingAsync(It.IsAny<PlaybackSession>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        Transport.Setup(t => t.GetVoiceChannelId(Player)).Returns(12UL);
        Transport.Setup(t => t.ReadTrack(Player)).Returns(Track);
        Transport.Setup(t => t.GetVolumePercent(Player)).Returns(Track.VolumePercent);
        Transport.Setup(t => t.TrySetVolumeAsync(Player, It.IsAny<float>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        Executor = new SessionBoundPlaybackExecutor(Sessions, Validator.Object, Transport.Object, Persistence.Object);
        Positions = new PlaybackPositionController(Executor, Sessions, Transport.Object, Persistence.Object);
    }

    internal async Task<PlaybackSession> StartAsync()
    {
        var session = await JoinAsync();
        StartAttempt(session);
        return session;
    }

    internal Guid StartAttempt(PlaybackSession session)
    {
        var attempt = Guid.NewGuid();
        var reservation = Sessions.ReserveControl(session, "play");
        try
        {
            Sessions.BeginAttempt(session, attempt, reservation, replace: true);
            Sessions.BindAttempt(session, attempt, 42, "track");
            Sessions.CompleteAttempt(session, attempt);
            return attempt;
        }
        finally
        {
            Sessions.ReleaseControl(reservation);
        }
    }

    internal Task<PlaybackSession> JoinAsync() =>
        Sessions.JoinAsync(7, () => Task.CompletedTask, () => Task.FromResult(Player),
            _ => Task.CompletedTask, (_, _) => throw new InvalidOperationException());
}
