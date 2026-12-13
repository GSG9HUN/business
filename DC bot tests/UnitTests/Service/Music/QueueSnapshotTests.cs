using System.Text.Json;
using API.Services.Playback;
using MelodiasMario.Identity.Core.Users;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Queue.Models;
using Moq;

namespace DC_bot_tests.UnitTests.Service.Music;

[Trait("Category", "Unit")]
public sealed class QueueSnapshotTests
{
    private const string Encoded = "QAAAQwIABFNvbmcABkF1dGhvcgAAAAAAACcQAAJpZAABABNodHRwczovL3lvdXR1LmJlL2lkAAd5b3V0dWJlAAAAAAAAAAA=";

    private static QueueItemRecord Row(int id, string? requester, ulong guild = 7) =>
        new(id, guild, id, Encoded, null, null, requester, QueueItemState.Queued, null, null,
            DateTimeOffset.UtcNow, null, null);

    [Fact]
    public async Task SnapshotUsesOneDistinctLookupAndOmitsCorruptOrForeignRowsWithoutRepair()
    {
        var queue = new Mock<IQueueRepository>(MockBehavior.Strict);
        var users = new Mock<IRequesterNameReader>(MockBehavior.Strict);
        var captured = Row(1, "<@1>") with { RequestedByDisplayName = " Captured " };
        var legacy = Row(3, "<@!42>") with { State = QueueItemState.Starting };
        var foreign = Row(5, "<@123>", 8);
        queue.Setup(q => q.GetQueuedItemsAsync(7, default)).ReturnsAsync(
            [captured, Row(2, null) with { TrackIdentifier = "broken" }, legacy, foreign]);
        queue.Setup(q => q.GetDisplayItemsAsync(7, default)).ReturnsAsync(
            [legacy, Row(4, " Legacy ") with { State = QueueItemState.Played, PlayedAtUtc = DateTimeOffset.UtcNow },
                Row(6, "<@42>"), foreign, Row(7, "<@99>")]);
        users.Setup(u => u.GetNamesAsync(new ulong[] { 42, 99 }, default))
            .ReturnsAsync(new Dictionary<ulong, string> { [42] = " Artist " });

        var service = new QueueSnapshotService(queue.Object, new RequesterDisplayNameResolver(users.Object));
        var result = await service.ReadAsync(7, default);
        Assert.Equal("7", result.GuildId);
        Assert.Equal(2, result.TrackCount);
        Assert.Equal([1, 2], result.Tracks.Select(t => t.Position));
        Assert.Equal(["1", "3"], result.Tracks.Select(t => t.QueueItemId));
        Assert.Equal(["Captured", "Artist"], result.Tracks.Select(t => t.RequestedBy));
        Assert.Equal("Queued", result.Tracks[1].State);
        Assert.Equal(["4", "3", "6", "7"], result.DisplayTracks.Select(t => t.QueueItemId));
        Assert.Equal(["Legacy", "Artist", "Artist", null], result.DisplayTracks.Select(t => t.RequestedBy));
        Assert.Equal("<@!42>", legacy.RequestedBy);
        users.Verify(u => u.GetNamesAsync(It.IsAny<ulong[]>(), default), Times.Once);
        queue.Verify(q => q.TryMarkQueuedAsSkippedAsync(7, 2, default), Times.Never);
        var json = JsonSerializer.SerializeToNode(result, JsonSerializerOptions.Web)!;
        Assert.Equal("3", json["tracks"]![1]!["queueItemId"]!.GetValue<string>());
        Assert.Equal("Played", json["displayTracks"]![0]!["state"]!.GetValue<string>());
        Assert.DoesNotContain(Encoded, json.ToJsonString());
    }

    [Fact]
    public async Task LargeSnapshotsUseBoundedBatchesAndNeverExposeRawMentions()
    {
        var users = new Mock<IRequesterNameReader>(MockBehavior.Strict);
        users.Setup(u => u.GetNamesAsync(It.IsAny<ulong[]>(), default))
            .ReturnsAsync(new Dictionary<ulong, string> { [1] = "<@123>" });
        var resolver = new RequesterDisplayNameResolver(users.Object);
        var rows = Enumerable.Range(1, 201).Select(id => Row(id, $"<@{id}>")).ToArray();
        var result = await resolver.ResolveQueueAsync(rows, rows, default);
        Assert.All(result.Waiting.Concat(result.Display), row => Assert.Null(row.RequestedBy));
        users.Verify(u => u.GetNamesAsync(It.Is<ulong[]>(ids => ids.Length == 200), default), Times.Once);
        users.Verify(u => u.GetNamesAsync(new ulong[] { 201 }, default), Times.Once);
        Assert.Null(await resolver.ResolveAsync("<@!bad>", null, default));
        Assert.Equal("Name", await resolver.ResolveAsync("<@1>", " Name ", default));
        users.VerifyNoOtherCalls();
    }
}
