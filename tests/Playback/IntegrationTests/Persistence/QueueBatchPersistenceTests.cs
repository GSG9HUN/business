using MelodiasMario.Playback.Core.Queue.Models;
using MelodiasMario.Playback.Persistence.Database;

namespace MelodiasMario.Playback.Tests.IntegrationTests.Persistence;

[Trait("Category", "Integration")]
public sealed class QueueBatchPersistenceTests(PlaybackDatabaseFixture database) : IClassFixture<PlaybackDatabaseFixture>
{
    [Fact]
    public async Task ConcurrentClaimsHaveOneOwnerAndCommittedRetriesCannotConsumeTheNextItem()
    {
        var queue = database.Queue;
        await queue.EnqueueManyAsync(7, [new("first", null, null, null), new("next", null, null, null)]);
        var attempts = await Task.WhenAll(queue.ClaimForStartAsync(7, Guid.NewGuid()), queue.ClaimForStartAsync(7, Guid.NewGuid()));
        var claim = Assert.Single(attempts, attempt => attempt.Status == QueueClaimStatus.Claimed).Claim!;
        Assert.Single(attempts, attempt => attempt.Status == QueueClaimStatus.Busy);
        var id = claim.Item.Id;
        var operation = claim.OperationId;
        Assert.Equal(id, (await queue.ClaimForStartAsync(7, operation)).Claim!.Item.Id);
        Assert.Equal(QueueClaimStatus.Busy, (await queue.ClaimForStartAsync(7, operation, id + 1)).Status);
        Assert.False(await queue.ReleaseStartAsync(7, id, Guid.NewGuid(), false));
        Assert.False(await queue.CompleteStartAsync(7, id, Guid.NewGuid(), "first", "PlaybackStarted"));
        Assert.True(await queue.CompleteStartAsync(7, id, operation, "first", "PlaybackStarted"));
        Assert.True(await queue.CompleteStartAsync(7, id, operation, "first", "PlaybackStarted"));
        Assert.Equal(QueueClaimStatus.Busy, (await queue.ClaimForStartAsync(7, operation)).Status);
        Assert.False(await queue.ReleaseStartAsync(7, id, operation, false));
        Assert.Equal("next", Assert.Single(await queue.GetQueuedItemsAsync(7)).TrackIdentifier);
    }

    [Fact]
    public async Task ReleaseRestoresCrossedItemsAndPendingSkipBlocksDestructiveEdits()
    {
        var queue = database.Queue;
        await queue.EnqueueManyAsync(8, [new("a", null, null, null), new("b", null, null, null), new("c", null, null, null)]);
        var ids = (await queue.GetQueuedItemsAsync(8)).Select(item => item.Id).ToArray();
        var operation = Guid.NewGuid();
        Assert.Equal(QueueClaimStatus.Claimed, (await queue.ClaimForSkipToAsync(8, operation, ids[2], ids)).Status);
        await Assert.ThrowsAsync<InvalidOperationException>(() => queue.MarkAllQueuedAsSkippedAsync(8));
        await Assert.ThrowsAsync<InvalidOperationException>(() => queue.RemoveQueuedItemAtAsync(8, 1));
        Assert.True(await queue.ReleaseStartAsync(8, ids[2], operation, false));
        Assert.False(await queue.ReleaseStartAsync(8, ids[2], operation, false));
        Assert.Equal(ids, (await queue.GetQueuedItemsAsync(8)).Select(item => item.Id));
    }

    [Fact]
    public async Task FreeAndExpiredGuildsCannotExceedOrReorderAboveCapacity()
    {
        var queue = database.Queue;
        var items = Enumerable.Range(1, 51).Select(id => new QueueItemToEnqueue($"song{id}", null, null, null)).ToArray();
        await Assert.ThrowsAsync<QueueCapacityExceededException>(() => queue.EnqueueManyAsync(9, items));
        Assert.Empty(await queue.GetQueuedItemsAsync(9));
        await using var db = await database.OpenAsync();
        var guild = new PlaybackGuild { GuildId = 9, IsPremium = true, PremiumUntilUtc = DateTimeOffset.UtcNow.AddMinutes(1) };
        db.GuildData.Add(guild);
        await db.SaveChangesAsync();
        await queue.EnqueueManyAsync(9, items);
        var ids = (await queue.GetQueuedItemsAsync(9)).Select(item => item.Id).ToArray();
        var reversed = ids.Reverse().ToArray();
        Assert.True(await queue.TryShuffleAsync(9, ids, reversed));
        guild.PremiumUntilUtc = DateTimeOffset.UtcNow.AddMinutes(-1);
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<QueueCapacityExceededException>(() => queue.TryShuffleAsync(9, reversed, ids));
        await Assert.ThrowsAsync<QueueCapacityExceededException>(() => queue.MoveQueuedItemAsync(9, reversed, 0, 1));
        Assert.Equal(reversed, (await queue.GetQueuedItemsAsync(9)).Select(item => item.Id));
    }
}
