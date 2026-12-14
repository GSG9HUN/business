using Lavalink4NET.Players;
using MelodiasMario.Playback.Core.Lifecycle.Models;
using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Core.PlaylistIntegration;
using MelodiasMario.Playback.Core.PlaylistIntegration.UseCases;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Events;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Lifecycle;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Playback;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Queue;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Queue.Models;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Tracks;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using MelodiasMario.Playback.Host.Runtime.Music.PlaylistService;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace MelodiasMario.Playback.Tests.UnitTests.Playlists;

[Trait("Category", "Unit")]
public sealed class LoadPlaylistUseCaseTests
{
    [Fact]
    public async Task ReadRejectsForeignPlaylistAndOrdersOccurrences()
    {
        var selection = new PlaylistSelection(123, 42, 17, null);
        var client = new Mock<IPlaylistClient>();
        var playlist = new OrderedPlaylist(123, 17, "Mix",
            [new(2, "Queue", "second", ""), new(1, "Queue", "first", "")]);
        client.SetupSequence(item => item.ReadAsync(selection, CancellationToken.None))
            .ReturnsAsync(playlist with
            {
                GuildId = 456
            })
            .ReturnsAsync(playlist with
            {
                Tracks = []
            })
            .ReturnsAsync(playlist);
        var loadPlaylistUseCase = new LoadPlaylistUseCase(client.Object);

        Assert.Null(await loadPlaylistUseCase.ExecuteAsync(selection, CancellationToken.None));
        Assert.Empty((await loadPlaylistUseCase.ExecuteAsync(selection, CancellationToken.None))!.Tracks);
        var result = await loadPlaylistUseCase.ExecuteAsync(selection, CancellationToken.None);
        Assert.Equal(new[] { "first", "second" }, result!.Tracks.Select(track => track.TrackIdentifier));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task EnqueuesOnceAndOnlyStartsWhileSessionIsCurrent(bool leaveAfterEnqueue)
    {
        var sessions = new GuildPlaybackSessions();
        var player = Mock.Of<ILavalinkPlayer>();
        var message = new Mock<IDiscordMessage> { DefaultValue = DefaultValue.Mock }.Object;
        var serializer = new Mock<ITrackSerializer> { DefaultValue = DefaultValue.Mock };
        var connections = new Mock<IPlayerConnectionService>();
        var queue = new Mock<IMusicQueueService>();
        var playback = new Mock<ITrackPlaybackService>();
        var events = new Mock<IPlaybackEventHandlerService>();
        var session = await sessions.JoinAsync(123, () => Task.CompletedTask, () => Task.FromResult(player),
            _ => Task.CompletedTask, (_, _) => throw new InvalidOperationException());
        connections.Setup(item => item.TryJoinAndValidateAsync(message, null, CancellationToken.None))
            .ReturnsAsync((player, (IDiscordChannel?)null, 123UL, true));
        var started = new PlaybackStartResult(PlaybackStartStatus.Started, Guid.NewGuid());
        playback.Setup(item => item.TryPlayNextTrackAsync(session, message.Channel, PlaybackStartReason.JoinQueue,
            null, CancellationToken.None)).ReturnsAsync(started);
        var service = new PlaylistPlaybackService(serializer.Object, queue.Object, connections.Object, events.Object,
            playback.Object, sessions, NullLogger<PlaylistPlaybackService>.Instance);

        var outcome = await service.EnqueueAsync(123, message, null, ["first", "second"], PlaybackStartReason.JoinQueue,
            async () =>
            {
                if (leaveAfterEnqueue)
                {
                    const LeavePhaseState done = LeavePhaseState.Succeeded;
                    await sessions.LeaveAsync(123, _ => Task.FromResult(new LeaveResult(done, done, done, done, done, done, done)));
                }
            }, CancellationToken.None);

        queue.Verify(item => item.EnqueueMany(123, It.Is<IReadOnlyCollection<QueueTrackToEnqueue>>(tracks => tracks.Count == 2),
            CancellationToken.None), Times.Once);
        Assert.Equal(leaveAfterEnqueue ? "PlaybackSuperseded" : null, outcome.Error);
        Assert.Equal(leaveAfterEnqueue ? null : started, outcome.Start);
        playback.Verify(item => item.TryPlayNextTrackAsync(session, message.Channel, PlaybackStartReason.JoinQueue,
            null, CancellationToken.None), leaveAfterEnqueue ? Times.Never() : Times.Once());
    }
}
