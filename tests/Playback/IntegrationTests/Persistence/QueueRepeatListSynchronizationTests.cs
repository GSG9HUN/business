using MelodiasMario.Playback.Core.Playback;
using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Core.Playback.UseCases;
using MelodiasMario.Playback.Core.Queue.Models;
using Npgsql;

namespace MelodiasMario.Playback.Tests.IntegrationTests.Persistence;

[Trait("Category", "Integration")]
public sealed class QueueRepeatListSynchronizationTests(PlaybackDatabaseFixture database) : IClassFixture<PlaybackDatabaseFixture>
{
    [Fact]
    public async Task CompetingTogglesEnableExactlyOneMode()
    {
        await database.Queue.EnqueueManyAsync(17, [Track("a")]);
        var results = await Task.WhenAll(
            database.Get<ToggleTrackRepeatUseCase>().ExecuteAsync(17, default),
            database.Get<ToggleListRepeatUseCase>().ExecuteAsync(17, default));

        Assert.Contains(RepeatChangeResult.Conflict, results);
        var enabled = Assert.Single(results, result => result is RepeatChangeResult.TrackEnabled or RepeatChangeResult.ListEnabled);
        Assert.Equal(enabled == RepeatChangeResult.TrackEnabled ? RepeatMode.One : RepeatMode.All,
            await database.Get<IRepeatModeRepository>().GetAsync(17, default));
    }

    [Fact]
    public async Task MobileRepeatUsesTheSameBatchAcrossModeChangesWithoutToggling()
    {
        var set = database.Get<SetRepeatModeUseCase>();
        Assert.Equal(RepeatChangeResult.Empty, await database.Get<ToggleListRepeatUseCase>().ExecuteAsync(18, default));
        await database.Queue.EnqueueManyAsync(18, [Track("a"), Track("a")]);
        Assert.Equal(RepeatChangeResult.ListEnabled, await set.ExecuteAsync(18, " ALL ", default));
        Assert.Equal(RepeatChangeResult.ListEnabled, await set.ExecuteAsync(18, "all", default));
        Assert.Equal(RepeatChangeResult.Invalid, await set.ExecuteAsync(18, "invalid", default));
        var batch = await database.Queue.GetActiveBatchItemsAsync(18);
        Assert.Equal(["a", "a"], batch.Select(item => item.TrackIdentifier));
        Assert.Equal(RepeatChangeResult.TrackEnabled, await set.ExecuteAsync(18, "one", default));
        Assert.Equal(RepeatMode.One, await database.Get<IRepeatModeRepository>().GetAsync(18, default));
        Assert.Equal(batch.ToArray(), (await database.Queue.GetActiveBatchItemsAsync(18)).ToArray());
        Assert.Equal(RepeatChangeResult.Disabled, await set.ExecuteAsync(18, "none", default));
        Assert.Equal(RepeatMode.None, await database.Get<IRepeatModeRepository>().GetAsync(18, default));
    }

    [Fact]
    public async Task ClearPreservesPlayedAndPlayingOccurrencesAndOnlyExcludesWaitingFromRepeat()
    {
        var queue = database.Queue;
        await queue.EnqueueManyAsync(11, [Track("a"), Track("b"), Track("c")]);
        Assert.Equal(RepeatChangeResult.ListEnabled, await database.Get<ToggleListRepeatUseCase>().ExecuteAsync(11, default));
        var first = (await queue.ClaimForStartAsync(11, Guid.NewGuid())).Claim!;
        Assert.True(await queue.CompleteStartAsync(11, first.Item.Id, first.OperationId, "a", "PlaybackStarted"));
        Assert.True(await queue.CompleteAttemptAsync(11, first.Item.Id, first.OperationId, true));
        var second = (await queue.ClaimForStartAsync(11, Guid.NewGuid())).Claim!;
        Assert.True(await queue.CompleteStartAsync(11, second.Item.Id, second.OperationId, "b", "PlaybackStarted"));
        Assert.Equal(1, await queue.MarkAllQueuedAsSkippedWithCountAsync(11));
        Assert.Equal(0, await queue.MarkAllQueuedAsSkippedWithCountAsync(11));
        Assert.Equal(QueueItemState.Played, (await queue.GetByIdAsync(first.Item.Id))!.State);
        Assert.Equal(QueueItemState.Playing, (await queue.GetByIdAsync(second.Item.Id))!.State);
        Assert.Equal(["a", "b"], (await queue.GetActiveBatchItemsAsync(11)).Select(item => item.TrackIdentifier));
        Assert.True(await queue.CompleteAttemptAsync(11, second.Item.Id, second.OperationId, true));
        Assert.True(await queue.RestartActiveBatchAsync(11));
        Assert.Equal(["a", "b"], (await queue.GetQueuedItemsAsync(11)).Select(item => item.TrackIdentifier));
    }

    [Fact]
    public async Task DuplicateTracksKeepRequesterAndAppendedTailAndEmitOnlyCommittedChanges()
    {
        var queue = database.Queue;
        await queue.EnqueueManyAsync(12, [Track("same", "alice"), Track("same", "bob")]);
        var ids = (await queue.GetQueuedItemsAsync(12)).Select(item => item.Id).ToArray();
        await queue.EnqueueManyAsync(12, [Track("tail", "charlie")]);
        await using var listener = new NpgsqlConnection(database.ConnectionString);
        await listener.OpenAsync();
        var events = new List<string>();
        listener.Notification += (_, notification) => events.Add(notification.Payload);
        await using var listen = new NpgsqlCommand("LISTEN queue_updates", listener);
        await listen.ExecuteNonQueryAsync();

        Assert.False(await queue.MoveQueuedItemAsync(12, ids, 0, 1));
        Assert.False(await queue.TryShuffleAsync(12, ids, [ids[1], ids[1]]));
        Assert.True(await queue.TryShuffleAsync(12, ids, [ids[1], ids[0]]));
        Assert.False(await queue.TryShuffleAsync(12, ids, [ids[1], ids[0]]));
        Assert.Equal(["bob", "alice", "charlie"], (await queue.GetActiveBatchItemsAsync(12)).Select(item => item.RequestedBy));
        var current = (await queue.GetQueuedItemsAsync(12)).Select(item => item.Id).ToArray();
        Assert.True(await queue.MoveQueuedItemAsync(12, current, 2, 1));
        foreach (var invalid in new[] { int.MinValue, 0, 4 })
        {
            var rejected = await queue.RemoveQueuedItemAtAsync(12, invalid);
            Assert.False(rejected.Success);
            Assert.Equal(3, rejected.QueueSize);
        }

        var removed = await queue.RemoveQueuedItemAtAsync(12, 3);
        Assert.Equal(ids[0], removed.RemovedItem!.Id);
        Assert.Equal(2, removed.QueueSize);
        Assert.Equal(["bob", "charlie"], (await queue.GetActiveBatchItemsAsync(12)).Select(item => item.RequestedBy));
        await queue.MarkAllQueuedAsSkippedAsync(12);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (!events.Contains("12|QueueCleared"))
        {
            await listener.WaitAsync(timeout.Token);
        }

        Assert.Equal(["12|QueueShuffled", "12|QueueItemMoved", "12|QueueItemRemoved", "12|QueueCleared"], events);
    }

    [Fact]
    public async Task PriorityBatchKeepsInputOrderAndOriginalRepeatChronology()
    {
        var queue = database.Queue;
        await queue.EnqueueManyAsync(16, [Track("a"), Track("b")]);
        await queue.EnqueueNextAsync(16, [Track("c"), Track("d")]);
        Assert.Equal(["c", "d", "a", "b"], (await queue.GetQueuedItemsAsync(16)).Select(item => item.TrackIdentifier));
        Assert.Equal(["a", "b", "c", "d"], (await queue.GetActiveBatchItemsAsync(16)).Select(item => item.TrackIdentifier));
    }

    [Theory]
    [InlineData(13, "move")]
    [InlineData(14, "remove")]
    [InlineData(15, "shuffle")]
    public async Task ParallelAppendAndEditPreserveMembershipAndCanonicalOrder(int guild, string action)
    {
        var guildId = (ulong)guild;
        var queue = database.Queue;
        await queue.EnqueueManyAsync(guildId, [Track("a"), Track("b"), Track("c")]);
        var ids = (await queue.GetQueuedItemsAsync(guildId)).Select(item => item.Id).ToArray();
        var append = queue.EnqueueManyAsync(guildId, [Track("tail")]);
        Task<bool> edit = action switch
        {
            "move" => queue.MoveQueuedItemAsync(guildId, ids, 0, 2),
            "remove" => RemoveSecondAsync(),
            _ => queue.TryShuffleAsync(guildId, ids, ids.Reverse().ToArray())
        };
        await Task.WhenAll(append, edit);

        var waiting = (await queue.GetQueuedItemsAsync(guildId)).Select(item => item.TrackIdentifier).ToArray();
        Assert.Equal(waiting, (await queue.GetActiveBatchItemsAsync(guildId)).Select(item => item.TrackIdentifier));
        string[] expected = action switch
        {
            "move" when await edit => ["b", "c", "a", "tail"],
            "move" => ["a", "b", "c", "tail"],
            "remove" => ["a", "c", "tail"],
            _ => ["c", "b", "a", "tail"]
        };
        Assert.Equal(expected, waiting);

        async Task<bool> RemoveSecondAsync() => (await queue.RemoveQueuedItemAtAsync(guildId, 2)).Success;
    }

    private static QueueItemToEnqueue Track(string name, string? requester = null) => new(name, null, null, requester);
}
