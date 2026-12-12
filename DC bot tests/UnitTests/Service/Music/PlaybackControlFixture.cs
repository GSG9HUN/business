using MelodiasMario.Playback.Core.Lifecycle;
using MelodiasMario.Playback.Core.Lifecycle.Sessions;
using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Playback.Internal;
using Moq;

namespace DC_bot_tests.UnitTests.Service.Music;

internal sealed class PlaybackControlFixture
{
    internal PlaybackControlTarget Target { get; } = new(7, 7, 12);
    internal PlayerHandle Player { get; } = new(7);
    internal PlaybackSessionStore<string> Sessions { get; } = new(Mock.Of<IPlaybackTransport>());
    internal Mock<IPlaybackSessionValidator> Validator { get; } = new();
    internal Mock<IPlaybackControlTransport> Transport { get; } = new();
    internal Mock<IPlaybackControlPersistence> Persistence { get; } = new();
    internal CurrentTrackSnapshot Track { get; } = new(Guid.NewGuid(), "Artist", "Title",
        TimeSpan.FromSeconds(15), TimeSpan.FromMinutes(3), false, 75.5f);
    internal SessionBoundPlaybackExecutor Executor { get; }

    internal PlaybackControlFixture()
    {
        Validator.Setup(v => v.ValidateExistingAsync(It.IsAny<PlaybackSession>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        Transport.Setup(t => t.GetVoiceChannelId(Player)).Returns(12UL);
        Transport.Setup(t => t.ReadTrack(Player)).Returns(Track);
        Transport.Setup(t => t.GetVolumePercent(Player)).Returns(Track.VolumePercent);
        Transport.Setup(t => t.TrySetVolumeAsync(Player, It.IsAny<float>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        Executor = new SessionBoundPlaybackExecutor(Sessions, Validator.Object, Transport.Object, Persistence.Object);
    }

    internal Task<PlaybackSession> JoinAsync() =>
        Sessions.JoinAsync(7, () => Task.CompletedTask, () => Task.FromResult(Player),
            _ => Task.CompletedTask, (_, _) => throw new InvalidOperationException());
}
