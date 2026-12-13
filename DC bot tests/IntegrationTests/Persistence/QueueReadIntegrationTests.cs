using DC_bot.Db;
using DC_bot.DependencyInjection;
using DC_bot.Entities.Guilds;
using DC_bot.Entities.MobileApps;
using DC_bot.Entities.Playback;
using DC_bot.Entities.Queue;
using DC_bot.Repositories.MobileApps;
using MelodiasMario.Playback.Core.Queue;
using MelodiasMario.Playback.Core.Queue.Models;
using MelodiasMario.Playback.Persistence.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace DC_bot_tests.IntegrationTests.Persistence;

[Trait("Category", "Integration")]
public sealed class QueueReadIntegrationTests
{
    [Fact]
    public async Task RegisteredQueriesKeepGuildOrderCurrentOccurrenceAndConditionalRepair()
    {
        await using var container = new PostgreSqlBuilder("postgres:16-alpine").Build();
        await container.StartAsync();
        await using var services = new ServiceCollection()
            .AddPersistenceServices(container.GetConnectionString())
            .BuildServiceProvider();
        var factory = services.GetRequiredService<IDbContextFactory<BotDbContext>>();
        await using var db = await factory.CreateDbContextAsync();
        await db.Database.EnsureCreatedAsync();
        await db.Database.ExecuteSqlRawAsync(PlaybackOutboxSchema.CreateV1);
        var queue = services.GetRequiredService<IQueueRepository>();
        var now = DateTimeOffset.UtcNow;
        db.MobileAppUsers.Add(new MobileAppUserEntity { DiscordUserId = ulong.MaxValue, Username = "fallback" });
        db.GuildData.AddRange(new GuildDataEntity { GuildId = 7 }, new GuildDataEntity { GuildId = 8 });
        await db.SaveChangesAsync();

        var users = services.GetRequiredService<MobileAppUserRepository>();
        var names = await users.GetNamesAsync([ulong.MaxValue, 123], default);
        Assert.Equal("fallback", Assert.Single(names).Value);

        var group = Guid.NewGuid();
        GuildQueueItemEntity Item(long id, ulong guildId, int position, QueueItemState state) => new()
        {
            Id = id,
            GuildId = guildId,
            Position = position,
            BatchPosition = position,
            State = state,
            AddedAtUtc = now,
            EnqueueGroupId = group,
            TrackIdentifier = "track" + id
        };

        db.GuildQueueItems.AddRange(Item(1, 7, 2, QueueItemState.Queued), Item(2, 7, 1, QueueItemState.Starting),
            Item(3, 7, 3, QueueItemState.Played), Item(4, 8, 1, QueueItemState.Queued));
        db.GuildPlaybackStates.Add(new GuildPlaybackStateEntity
        {
            GuildId = 7, QueueItemId = 3, CurrentTrackIdentifier = "track3"
        });
        db.PlaybackBatches.AddRange(
            new PlaybackBatchEntity { Id = 11, GuildId = 7, CreatedAtUtc = now, CompletedAtUtc = now },
            new PlaybackBatchEntity { Id = 12, GuildId = 7, CreatedAtUtc = now },
            new PlaybackBatchEntity { Id = 13, GuildId = 8, CreatedAtUtc = now });
        db.PlaybackBatchItems.Add(new PlaybackBatchItemEntity
        {
            BatchId = 12, Position = 1, TrackIdentifier = "track1", AddedAtUtc = now, EnqueueGroupId = group
        });
        await db.SaveChangesAsync();

        var waiting = await queue.GetQueuedItemsAsync(7);
        Assert.Equal([2L, 1L], waiting.Select(row => row.Id));
        var display = await queue.GetDisplayItemsAsync(7);
        Assert.Equal([2L, 1L, 3L], display.Select(row => row.Id));
        Assert.Equal(QueueItemState.Playing, display[^1].State);
        var selected = await queue.GetSnapshotItemsAsync(7, [1L, 4L], default);
        Assert.Equal(1L, Assert.Single(selected).Id);
        var history = await queue.GetRecentBatchesAsync(7);
        Assert.Equal([12L, 11L], history.Select(batch => batch.Id));
        Assert.Equal([1, 0], history.Select(batch => batch.TrackCount));
        Assert.Equal(12L, Assert.Single(await queue.GetRecentBatchesAsync(7, 1)).Id);

        Assert.False(await queue.TryMarkQueuedAsSkippedAsync(7, 4));
        Assert.False(await queue.TryMarkQueuedAsSkippedAsync(7, 2));
        Assert.True(await queue.TryMarkQueuedAsSkippedAsync(7, 1));
        Assert.False(await queue.TryMarkQueuedAsSkippedAsync(7, 1));
        Assert.Equal(2L, Assert.Single(await queue.GetQueuedItemsAsync(7)).Id);
        Assert.Equal(4L, Assert.Single(await queue.GetQueuedItemsAsync(8)).Id);
    }
}
