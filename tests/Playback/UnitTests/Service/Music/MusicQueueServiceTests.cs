using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Queue.Models;
using MelodiasMario.Playback.Core.Queue.UseCases;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;
using MelodiasMario.Playback.Host.Discord.Features.Playback.Presentation;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Playback;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Tracks;
using MelodiasMario.Playback.Host.Runtime.Music.Queue;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace MelodiasMario.Playback.Tests.UnitTests.Service.Music;

[Trait("Category", "Unit")]
public sealed class MusicQueueServiceTests
{
    private readonly Mock<IQueueRepository> _queue = new(MockBehavior.Strict);
    private readonly Mock<ITrackSerializer> _serializer = new(MockBehavior.Strict);
    private readonly Mock<ICurrentTrackService> _current = new(MockBehavior.Strict);
    private readonly GetQueueUseCase<ILavaLinkTrack> _getQueue;
    private readonly FindQueueTrackUseCase<ILavaLinkTrack> _find;

    public MusicQueueServiceTests()
    {
        var reader = new QueueTrackReader(_serializer.Object, _current.Object, NullLogger<QueueTrackReader>.Instance);
        _getQueue = new(_queue.Object, reader);
        _find = new(_queue.Object, reader);
    }

    private static QueueItemRecord Row(int id, QueueItemState state = QueueItemState.Queued, ulong guild = 7) =>
        new(id, guild, id, $"track{id}", null, null, null, state, null, null, DateTimeOffset.UtcNow, null, null);

    private static ILavaLinkTrack Track(string title) =>
        Mock.Of<ILavaLinkTrack>(track => track.Title == title && track.Author == "Artist"
            && track.Duration == TimeSpan.FromMinutes(3));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ShuffleUsesDecodedOccurrenceIdsAndReportsConcurrentEdits(bool saved)
    {
        _queue.Setup(q => q.GetQueuedItemsAsync(7, default))
            .ReturnsAsync([Row(1), Row(2), Row(3) with { TrackIdentifier = "track1" }]);
        _serializer.Setup(s => s.Deserialize("track1", null)).Returns(Track("same"));
        _serializer.Setup(s => s.Deserialize("track2", null)).Throws<FormatException>();
        _queue.Setup(q => q.TryMarkQueuedAsSkippedAsync(7, 2, default)).ReturnsAsync(true);
        _queue.Setup(q => q.TryShuffleAsync(7,
            It.Is<IReadOnlyList<long>>(ids => ids.SequenceEqual(new long[] { 1, 3 })),
            It.Is<IReadOnlyList<long>>(ids => ids.SequenceEqual(new long[] { 3, 1 })), default)).ReturnsAsync(saved);

        var shuffle = new ShuffleQueueUseCase<ILavaLinkTrack>(_getQueue, _queue.Object);
        Assert.Equal(new QueueShuffleResult(saved, 2, !saved), await shuffle.ExecuteAsync(7, default));
        _queue.VerifyAll();
    }

    [Fact]
    public async Task SmallQueueCannotBeShuffled()
    {
        _queue.Setup(q => q.GetQueuedItemsAsync(7, default)).ReturnsAsync([Row(1)]);
        _serializer.Setup(s => s.Deserialize("track1", null)).Returns(Track("only"));
        var shuffle = new ShuffleQueueUseCase<ILavaLinkTrack>(_getQueue, _queue.Object);
        Assert.Equal(new QueueShuffleResult(false, 1), await shuffle.ExecuteAsync(7, default));
    }

    [Fact]
    public async Task MoveUsesOnlyTheGuildWaitingSnapshotAndRejectsBadIndicesBeforeWriting()
    {
        _queue.Setup(q => q.GetQueuedItemsAsync(7, default))
            .ReturnsAsync([Row(3), Row(5, guild: 8), Row(4, QueueItemState.Played), Row(1)]);
        _queue.Setup(q => q.MoveQueuedItemAsync(7,
            It.Is<IReadOnlyList<long>>(ids => ids.SequenceEqual(new long[] { 3, 1 })), 0, 1, default)).ReturnsAsync(false);
        var move = new MoveQueueItemUseCase(_queue.Object);
        Assert.False((await move.ExecuteAsync(7, -1, 1, default)).Success);
        Assert.False((await move.ExecuteAsync(7, 0, 2, default)).Success);
        Assert.Equal(new QueueMoveResult(false, 0, 1, 2), await move.ExecuteAsync(7, 0, 1, default));
        _queue.VerifyAll();
    }

    [Fact]
    public async Task RemoveReportsActualSizeAndToleratesAnUnreadableTitle()
    {
        _queue.Setup(q => q.RemoveQueuedItemAtAsync(7, 1, default)).ReturnsAsync(new QueueItemRemovalRecord(true, 2, Row(3)));
        _queue.Setup(q => q.RemoveQueuedItemAtAsync(7, 0, default)).ReturnsAsync(new QueueItemRemovalRecord(false, 2, null));
        _serializer.Setup(s => s.Deserialize("track3", 3)).Throws<FormatException>();
        var service = new MusicQueueService(_getQueue, _queue.Object, _serializer.Object,
            new(_queue.Object), new(_queue.Object), new(_queue.Object), new(_queue.Object), new(_getQueue, _queue.Object));
        Assert.Equal(new QueueRemoveResult(true, 1, 2, null), await service.RemoveAt(7, 1));
        Assert.Equal(new QueueRemoveResult(false, 0, 2, null), await service.RemoveAt(7, 0));
        _serializer.VerifyAll();
    }

    [Fact]
    public async Task AddPreservesMetadataRoutesPriorityAndRejectsInvalidBatchesBeforeWriting()
    {
        QueueItemToEnqueue[] batch = [new("encoded", "url", "YouTube", "user", "Alice")];
        _queue.Setup(q => q.EnqueueManyAsync(7, batch, default)).Returns(Task.CompletedTask);
        _queue.Setup(q => q.EnqueueNextAsync(7, batch, default)).Returns(Task.CompletedTask);
        var add = new AddToQueueUseCase(_queue.Object);
        await add.ExecuteAsync(7, batch, false, default);
        await add.ExecuteAsync(7, batch, true, default);
        await add.ExecuteAsync(7, [], false, default);
        await Assert.ThrowsAsync<ArgumentException>(() => add.ExecuteAsync(7, [batch[0], batch[0] with { TrackIdentifier = " " }], false, default));
        _queue.VerifyAll();
    }

    [Fact]
    public async Task CancelledMutationsDoNotReadOrWrite()
    {
        var token = new CancellationToken(true);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new ClearQueueUseCase(_queue.Object).ExecuteAsync(7, token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new AddToQueueUseCase(_queue.Object).ExecuteAsync(7, [], false, token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new MoveQueueItemUseCase(_queue.Object).ExecuteAsync(7, 0, 1, token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new RemoveQueueItemUseCase(_queue.Object).ExecuteAsync(7, 1, _ => null, token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new ShuffleQueueUseCase<ILavaLinkTrack>(_getQueue, _queue.Object).ExecuteAsync(7, token));
        _queue.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task BothViewsOnlyRepairCorruptWaitingOccurrences(bool mutableCopy)
    {
        var service = new MusicQueueService(_getQueue, _queue.Object, _serializer.Object,
            new(_queue.Object), new(_queue.Object), new(_queue.Object), new(_queue.Object), new(_getQueue, _queue.Object));
        _queue.Setup(q => q.GetQueuedItemsAsync(7, default))
            .ReturnsAsync([Row(1), Row(2), Row(3, QueueItemState.Starting), Row(4, guild: 8), Row(5)]);
        _serializer.Setup(s => s.Deserialize("track1", null)).Returns(Track("first"));
        _serializer.Setup(s => s.Deserialize("track2", null)).Throws<FormatException>();
        _serializer.Setup(s => s.Deserialize("track3", null)).Throws<FormatException>();
        _serializer.Setup(s => s.Deserialize("track5", null)).Returns(Track("last"));
        _queue.Setup(q => q.TryMarkQueuedAsSkippedAsync(7, 2, default)).ReturnsAsync(false);

        var tracks = mutableCopy ? await service.GetQueue(7) : await service.ViewQueue(7);
        Assert.Equal(["first", "last"], tracks.Select(t => t.Title));
        _queue.Verify(q => q.TryMarkQueuedAsSkippedAsync(7, 2, default), Times.Once);
        _serializer.Verify(s => s.Deserialize("track4", null), Times.Never);
        _current.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CurrentTrackAloneKeepsTheQueueVisible(bool playing)
    {
        _queue.Setup(q => q.GetQueuedItemsAsync(7, default)).ReturnsAsync([]);
        _current.Setup(c => c.GetCurrentTrackAsync(7, default)).ReturnsAsync(playing ? Track("now") : null);
        var view = await _getQueue.ExecuteAsync(7, true, default);
        Assert.Equal(!playing, view.IsEmpty);
        Assert.Empty(view.Waiting);
        Assert.Equal(playing ? "now" : null, view.Current?.Title);
    }

    [Fact]
    public async Task CancellationIsNeverTreatedAsCorruption()
    {
        _queue.Setup(q => q.GetQueuedItemsAsync(7, default)).ReturnsAsync([Row(1)]);
        _serializer.Setup(s => s.Deserialize("track1", null)).Throws<OperationCanceledException>();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _getQueue.ExecuteAsync(7, true, default));
        _queue.Verify(q => q.TryMarkQueuedAsSkippedAsync(7, 1, default), Times.Never);
    }

    [Fact]
    public async Task FindRetainsIndicesBoundsLabelsAndNeverRepairs()
    {
        var rows = Enumerable.Range(1, 16).Select(id => Row(id)).ToArray();
        rows[0] = Row(1, QueueItemState.Starting);
        _queue.Setup(q => q.GetQueuedItemsAsync(7, default)).ReturnsAsync(rows);
        _serializer.Setup(s => s.Deserialize("track2", 2)).Throws<FormatException>();
        foreach (var id in Enumerable.Range(3, 10))
        {
            _serializer.Setup(s => s.Deserialize($"track{id}", id)).Returns(Track("Match\r\n" + new string('x', 160)));
        }

        var results = await _find.ExecuteAsync(7, " mAtCh ", default);
        Assert.NotNull(results);
        Assert.Equal(Enumerable.Range(3, 10), results.Select(r => r.Key));
        Assert.All(results, result =>
        {
            Assert.Equal(150, result.Value.Length);
            Assert.EndsWith("...", result.Value);
            Assert.DoesNotContain('\n', result.Value);
            Assert.DoesNotContain('\r', result.Value);
        });
        _queue.Verify(q => q.TryMarkQueuedAsSkippedAsync(7, 2, default), Times.Never);
    }

    [Fact]
    public async Task InvalidSearchDoesNotQueryStorageAndPreviewStillListsAllMatches()
    {
        Assert.Null(await _find.ExecuteAsync(7, "  ", default));
        Assert.Null(await _find.ExecuteAsync(7, new string('a', 201), default));
        _queue.VerifyNoOtherCalls();
        _queue.Setup(q => q.GetQueuedItemsAsync(7, default)).ReturnsAsync([Row(1)]);
        _serializer.Setup(s => s.Deserialize("track1", 1)).Returns(Track("one"));
        Assert.Empty((await _find.ExecuteAsync(7, "missing", default))!);
        Assert.Equal("Artist - one", Assert.Single((await _find.ExecuteAsync(7, null, default))!).Value);
    }

    [Fact]
    public async Task HistoryHandlesNoBatchesWithoutConsultingThePlayer()
    {
        _queue.Setup(q => q.GetRecentBatchesAsync(7, 25, default)).ReturnsAsync([]);
        var history = new GetQueueHistoryUseCase(_queue.Object);
        Assert.Empty(await history.ExecuteAsync(7, default));
        _current.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("hu")]
    [InlineData("en")]
    public async Task HistoryPagesKeepNewestFirstAndQueuePagesKeepCurrentHeading(string language)
    {
        var fileSystem = new Mock<IFileSystem>();
        var path = Path.Combine(AppContext.BaseDirectory, "localization", language + ".json");
        fileSystem.Setup(f => f.FileExists(It.IsAny<string>())).Returns(true);
        fileSystem.Setup(f => f.ReadAllText(It.IsAny<string>())).Returns(File.ReadAllText(path));
        var localization = new LocalizationService(NullLogger<LocalizationService>.Instance, fileSystem.Object);
        localization.ApplyOwnerLanguage(7, language);
        var responses = new ResponseBuilder(localization);
        var batches = Enumerable.Range(1, 11).Reverse()
            .Select(id => new PlaybackBatchRecord(id, DateTimeOffset.UtcNow, null, 2)).ToArray();
        _queue.Setup(q => q.GetRecentBatchesAsync(7, 25, default)).ReturnsAsync(batches);
        var history = await new GetQueueHistoryUseCase(_queue.Object).ExecuteAsync(7, default);
        var pages = responses.BuildHistoryPages(7, history);
        var first = await pages.LoadPageAsync(1, default);
        var last = await pages.LoadPageAsync(2, default);
        Assert.Equal(2, first.PageCount);
        Assert.StartsWith("**#11 ", first.Description);
        Assert.StartsWith("**#1 ", last.Description);
        Assert.Equal(11, first.TotalItems);
        var queuePages = responses.BuildQueuePages(7, Enumerable.Repeat(Track("song"), 11).ToArray(), Track("current"));
        var second = await queuePages.LoadPageAsync(2, default);
        Assert.Contains("current", second.Description);
        Assert.Contains("11", second.Description);
        Assert.Contains("song", second.Description);
    }
}
