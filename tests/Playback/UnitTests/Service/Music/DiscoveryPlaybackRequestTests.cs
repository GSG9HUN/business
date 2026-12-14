using Lavalink4NET.Players;
using Lavalink4NET.Rest.Entities.Tracks;
using MelodiasMario.Playback.Core.Discovery;
using MelodiasMario.Playback.Core.DiscoveryIntegration;
using MelodiasMario.Playback.Core.DiscoveryIntegration.UseCases;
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
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Commands;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;
using MelodiasMario.Playback.Host.Discord.Features.Discovery.Commands;
using MelodiasMario.Playback.Host.Discord.Features.Discovery.SlashCommands;
using MelodiasMario.Playback.Host.Discord.Features.Playback.Presentation;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Discovery;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Events;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Lifecycle;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Models;
using MelodiasMario.Playback.Host.Runtime.Music.Lifecycle.Sessions;
using MelodiasMario.Playback.Host.Runtime.Music.Playback;
using MelodiasMario.Playback.Host.Runtime.Music.Tracks;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PlaybackSession = MelodiasMario.Playback.Core.Lifecycle.Sessions.PlaybackSession;

namespace MelodiasMario.Playback.Tests.UnitTests.Service.Music;

[Trait("Category", "Unit")]
public sealed class DiscoveryPlaybackRequestTests
{
    private readonly Mock<IDiscoveryClient> _discovery = new(MockBehavior.Strict);
    private readonly Mock<ISearchPickerClient> _picker = new(MockBehavior.Strict);
    private readonly Mock<IQueueRepository> _queue = new(MockBehavior.Strict);
    private readonly Mock<ITrackStartTransport> _transport = new(MockBehavior.Strict);
    private readonly Mock<IPlaybackRequestContext> _context = new(MockBehavior.Strict);
    private readonly PickerSelections _selections = new();
    private readonly PlaybackSessionStore<object> _sessions = new(Mock.Of<IPlaybackTransport>());
    private readonly PlaybackRequest _request = new(123, 42, "Alice", "<@42>", "artist title", "YouTube");

    public DiscoveryPlaybackRequestTests()
    {
        _context.SetupGet(c => c.Feedback).Returns(Mock.Of<IPlaybackFeedback>());
    }

    private async Task<PlaybackSession> JoinAsync()
    {
        var session = await _sessions.JoinAsync(123, () => Task.CompletedTask, () => Task.FromResult(new PlayerHandle(123)),
            _ => Task.CompletedTask, (_, _) => throw new InvalidOperationException());
        _context.Setup(c => c.JoinAsync(default)).ReturnsAsync(session);
        return session;
    }

    private Task<PlaybackRequestOutcome> PlayAsync(PlaybackRequest request, bool priority = false, CancellationToken token = default)
    {
        var starter = new TrackStarter(_sessions, _queue.Object, _transport.Object, Mock.Of<ITrackStartRecovery>());
        var writer = new PlaybackQueueWriter(_sessions, new AddToQueueUseCase(_queue.Object), _transport.Object, starter);
        var handler = new PlaybackRequestHandler(_discovery.Object, _picker.Object, _selections, _sessions, writer);
        return priority
            ? new PlayNextTrackUseCase(handler).ExecuteAsync(request, _context.Object, token)
            : new PlayTrackUseCase(handler).ExecuteAsync(request, _context.Object, token);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DiscordAdapterChecksTheExistingVoiceChannelBeforeJoiningOrResolvingTracks(bool sameChannel)
    {
        const string encoded = "QAAAQwIABFNvbmcABkF1dGhvcgAAAAAAACcQAAJpZAABABNodHRwczovL3lvdXR1LmJlL2lkAAd5b3V0dWJlAAAAAAAAAAA=";
        var sessions = new GuildPlaybackSessions();
        var player = Mock.Of<ILavalinkPlayer>(p => p.VoiceChannelId == 7UL);
        var voice = Mock.Of<IDiscordChannel>(c => c.Guild.Id == 123UL && c.Id == (sameChannel ? 7UL : 8UL));
        var message = Mock.Of<IDiscordMessage>(m => m.Channel.Guild.Id == 123UL && m.Author.Id == 42UL && m.Author.Username == "Alice");
        var notifications = new Mock<ITrackNotificationService>();
        var connection = new Mock<IPlayerConnectionService>(MockBehavior.Strict);
        var events = new Mock<IPlaybackEventHandlerService>();
        var captured = await sessions.JoinAsync(123, () => Task.CompletedTask, () => Task.FromResult(player),
            _ => Task.CompletedTask, (_, _) => throw new InvalidOperationException());
        var starter = new TrackStarter(sessions.Store, _queue.Object, _transport.Object, Mock.Of<ITrackStartRecovery>());
        var writer = new PlaybackQueueWriter(sessions.Store, new AddToQueueUseCase(_queue.Object), _transport.Object, starter);
        var handler = new PlaybackRequestHandler(_discovery.Object, _picker.Object, _selections, sessions.Store, writer);
        var service = new PlaybackRequestService(new(handler), new(handler), notifications.Object, connection.Object, events.Object,
            sessions, NullLogger<PlaybackRequestService>.Instance, Mock.Of<ISearchPickerHandler>(), Mock.Of<IRecommendationService>(),
            Mock.Of<ILocalizationService>(), new LavalinkTrackSerializer());
        if (sameChannel)
        {
            connection.Setup(c => c.TryJoinAndValidateAsync(message, voice, default)).ReturnsAsync((player, voice, 123UL, true));
            _discovery.Setup(d => d.LoadTracksAsync(42, "artist", "Spotify", default)).ReturnsAsync(new DiscoveredTracks(false, [encoded]));
            _picker.Setup(p => p.ConfigurePickerAsync(42, null, default)).ReturnsAsync(false);
            _transport.Setup(t => t.HasCurrentTrack(sessions.ToCore(captured))).Returns(true);
            _queue.Setup(q => q.EnqueueManyAsync(123, It.IsAny<IReadOnlyList<QueueItemToEnqueue>>(), default)).Returns(Task.CompletedTask);
        }

        var result = await service.PlayAsyncQuery(voice, "artist", message, TrackSearchMode.Spotify, "Mobile", default);

        if (!sameChannel)
        {
            Assert.Equal(PlaybackStartStatus.NotStarted, result.Status);
            connection.VerifyNoOtherCalls();
            _discovery.VerifyNoOtherCalls();
            _queue.VerifyNoOtherCalls();
            notifications.Verify(n => n.SendValidationAsync(message.Channel, LocalizationKeys.PlaybackWrongVoiceChannel, default), Times.Once);
            return;
        }

        Assert.Equal(PlaybackStartStatus.Queued, result.Status);
        events.Verify(e => e.RegisterPlaybackFinishedHandler(123, player, message.Channel), Times.Once);
        var items = (IReadOnlyList<QueueItemToEnqueue>)Assert.Single(_queue.Invocations).Arguments[1];
        Assert.Equal(new QueueItemToEnqueue(encoded, "https://youtu.be/id", "Spotify", "<@42>", "Mobile"), Assert.Single(items));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SelectionUsesCapturedIdentityUriAndRequestedInsertionOrder(bool priority)
    {
        var session = await JoinAsync();
        string[] tracks = ["one", "two"];
        _discovery.Setup(d => d.LoadTracksAsync(42, "artist title", "YouTube", default)).ReturnsAsync(new DiscoveredTracks(false, tracks));
        _picker.Setup(p => p.ConfigurePickerAsync(42, null, default)).ReturnsAsync(true);
        _context.Setup(c => c.SelectAsync(session, tracks, It.IsAny<PickerSelections.Selection>(), default)).ReturnsAsync(1);
        _context.Setup(c => c.ReadUri("two")).Returns("https://example.com/two");
        _transport.Setup(t => t.HasCurrentTrack(session)).Returns(true);
        QueueItemToEnqueue[] expected = [new("two", "https://example.com/two", "YouTube", "<@42>", "Alice")];
        if (priority)
        {
            _queue.Setup(q => q.EnqueueNextAsync(123, expected, default)).Returns(Task.CompletedTask);
        }
        else
        {
            _queue.Setup(q => q.EnqueueManyAsync(123, expected, default)).Returns(Task.CompletedTask);
        }

        var outcome = await PlayAsync(_request, priority);
        Assert.Equal(new PlaybackStartResult(PlaybackStartStatus.Queued, _request.OperationId), outcome.Result);
        _queue.VerifyAll();
        _context.VerifyAll();
        var reservation = _sessions.ReserveControl(session, "after");
        _sessions.ReleaseControl(reservation);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DirectTrackAndPlaylistSkipPickerAndPreserveSourceUrls(bool playlist)
    {
        var session = await JoinAsync();
        const string url = "https://example.com/link";
        var request = _request with
        {
            Query = url,
            RequestedBy = " Mobile "
        };
        _discovery.Setup(d => d.LoadTracksAsync(42, url, "YouTube", default))
            .ReturnsAsync(new DiscoveredTracks(playlist, ["one", "two"]));
        _transport.Setup(t => t.HasCurrentTrack(session)).Returns(true);
        _context.Setup(c => c.ReadUri(It.IsAny<string>())).Returns((string track) => "https://example.com/" + track);
        _queue.Setup(q => q.EnqueueNextAsync(123, It.IsAny<IReadOnlyList<QueueItemToEnqueue>>(), default)).Returns(Task.CompletedTask);
        var outcome = await PlayAsync(request, true);
        Assert.Equal(PlaybackStartStatus.Queued, outcome.Result.Status);
        var items = (IReadOnlyList<QueueItemToEnqueue>)Assert.Single(_queue.Invocations).Arguments[1];
        Assert.Equal(playlist ? new[] { "https://example.com/one", "https://example.com/two" } : [url], items.Select(i => i.SourceQuery));
        Assert.All(items, item => Assert.Equal("Mobile", item.RequestedByDisplayName));
        _picker.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task EmptyQueryNoResultsAndCancelledPickerNeverEnqueue(bool priority)
    {
        Assert.True((await PlayAsync(_request with
        {
            Query = " "
        }, priority)).LoadFailed);
        _context.VerifyNoOtherCalls();
        await JoinAsync();
        _discovery.SetupSequence(d => d.LoadTracksAsync(42, "artist title", "YouTube", default))
            .ReturnsAsync(new DiscoveredTracks(false, []))
            .ReturnsAsync(new DiscoveredTracks(false, ["one"]));
        Assert.True((await PlayAsync(_request, priority)).LoadFailed);
        _picker.Setup(p => p.ConfigurePickerAsync(42, null, default)).ReturnsAsync(true);
        _context.Setup(c => c.SelectAsync(It.IsAny<PlaybackSession>(), It.IsAny<IReadOnlyList<string>>(),
            It.IsAny<PickerSelections.Selection>(), default)).ReturnsAsync((int?)null);
        var cancelled = await PlayAsync(_request, priority);
        Assert.False(cancelled.Notify);
        Assert.False(cancelled.LoadFailed);
        Assert.Equal(PlaybackStartStatus.NotStarted, cancelled.Result.Status);
        _queue.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DelayedPreferenceCannotResurrectCancelledOrReplacedSession(bool cancelRequest)
    {
        await JoinAsync();
        var reply = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _discovery.Setup(d => d.LoadTracksAsync(42, "artist title", "YouTube", default)).ReturnsAsync(new DiscoveredTracks(false, ["one"]));
        _picker.Setup(p => p.ConfigurePickerAsync(42, null, default)).Returns(reply.Task);
        var pending = PlayAsync(_request);
        if (cancelRequest)
        {
            _selections.Cancel(123, 42);
        }
        else
        {
            var ok = LeavePhaseState.Succeeded;
            await _sessions.LeaveAsync(123, _ => Task.FromResult(new LeaveResult(ok, ok, ok, ok, ok, ok, ok)));
        }

        reply.SetResult(true);
        Assert.Equal(PlaybackStartStatus.Superseded, (await pending).Result.Status);
        _picker.VerifyAll();
        _queue.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SlowProviderCannotReplaceNewerChoice()
    {
        await JoinAsync();
        var reply = new TaskCompletionSource<DiscoveredTracks>(TaskCreationOptions.RunContinuationsAsynchronously);
        _discovery.Setup(d => d.LoadTracksAsync(42, "artist title", "YouTube", default)).Returns(reply.Task);
        var pending = PlayAsync(_request);
        using var newer = _selections.Begin(123, 42);
        reply.SetResult(new DiscoveredTracks(false, ["late"]));
        Assert.Equal(PlaybackStartStatus.Superseded, (await pending).Result.Status);
        Assert.True(newer.IsCurrent);
        _picker.VerifyNoOtherCalls();
        _queue.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task JoinTimeoutAndCallerCancellationNeverLoadTracks()
    {
        _context.Setup(c => c.JoinAsync(default)).ThrowsAsync(new TimeoutException());
        var failed = await PlayAsync(_request);
        Assert.Equal(PlaybackStartStatus.NotStarted, failed.Result.Status);
        Assert.False(failed.LoadFailed);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => PlayAsync(_request, true, new CancellationToken(true)));
        _context.Verify(c => c.JoinAsync(It.IsAny<CancellationToken>()), Times.Once);
        _discovery.VerifyNoOtherCalls();
        _queue.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("changed")]
    [InlineData("current")]
    public async Task SaveUsesOneMatchingSnapshotOnly(string? uri)
    {
        var reader = new Mock<ICurrentTrackReader>();
        var discoveryClient = new Mock<IDiscoveryClient>(MockBehavior.Strict);
        var seed = new TrackSeed("youtube", "video", "encoded", "Title", "Artist", uri);
        reader.Setup(item => item.CaptureAsync(123, default)).ReturnsAsync(uri is null ? null : seed);
        var saveCurrentFavoriteUseCase = new SaveCurrentFavoriteUseCase(reader.Object, discoveryClient.Object);
        if (uri == "current")
        {
            discoveryClient.Setup(item => item.SaveAsync(42, seed, default)).ReturnsAsync(new SavedFavorite(7, seed.Encoded, seed.Title, seed.Author));
        }

        var result = await saveCurrentFavoriteUseCase.ExecuteAsync(123, 42, "current", default);

        Assert.Equal(uri == "current" ? 7L : (long?)null, result?.Id);
        reader.Verify(item => item.CaptureAsync(123, default), Times.Once);
        discoveryClient.VerifyAll();
    }

    [Fact]
    public async Task TextAndSlashUseTheSameFavoriteArguments()
    {
        var message = new Mock<IDiscordMessage>();
        message.SetupGet(item => item.Content).Returns("!favorite remove 17");
        var favoriteService = new Mock<IFavoriteService>();
        favoriteService.Setup(item => item.ExecuteAsync(message.Object, "remove 17", default))
            .ReturnsAsync(PlaybackControlResult.Succeeded("removed"));
        var command = new FavoriteCommand(favoriteService.Object, Mock.Of<ILocalizationService>(), Mock.Of<IResponseBuilder>(),
            NullLogger<FavoriteCommand>.Instance, null!);
        var executor = new Mock<ISlashCommandExecutor>();
        var context = Mock.Of<ISlashInteractionContext>();
        var slash = new FavoriteSlashCommand(executor.Object, Mock.Of<ISlashInteractionContextFactory>());

        await command.ExecuteAsync(message.Object);
        await slash.ExecuteAsync(context, "remove 17");

        favoriteService.VerifyAll();
        executor.Verify(item => item.ExecuteAsync(new SlashCommandExecutionRequest(
            CommandNames.Favorite, context, "remove 17", true, true, true), default), Times.Once);
    }
}
