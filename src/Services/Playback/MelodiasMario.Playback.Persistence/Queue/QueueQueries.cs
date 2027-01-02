using MelodiasMario.Playback.Core.Queue.Models;
using MelodiasMario.Playback.Persistence.Queue.Entities;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Persistence.Queue;

/// <summary>Guild-scoped EF queries. Read the mapped queue set within the current Playback context.</summary>
public static class QueueQueries
{
    /// <summary>Reads the requested snapshot occurrences within one guild.</summary>
    public static async Task<IReadOnlyList<QueueItemRecord>> GetSnapshotItemsAsync(
        IQueryable<GuildQueueItemEntity> items,
        ulong guildId,
        IReadOnlyCollection<long> queueItemIds,
        CancellationToken cancellationToken
    )
    {
        return await items.AsNoTracking()
            .Where(item => item.GuildId == guildId && queueItemIds.Contains(item.Id))
            .Select(QueueItemMapper.Projection)
            .ToListAsync(cancellationToken);
    }

    /// <summary>Includes the current playback occurrence in the active queue display.</summary>
    public static async Task<IReadOnlyList<QueueItemRecord>> GetDisplayItemsAsync(
        IQueryable<GuildQueueItemEntity> items,
        ulong guildId,
        long? currentId,
        CancellationToken cancellationToken
    )
    {
        var activeBatches = items.Where(item => item.GuildId == guildId
                && (item.State == QueueItemState.Queued
                    || item.State == QueueItemState.Starting
                    || item.State == QueueItemState.Playing
                    || item.Id == currentId))
            .Select(item => item.EnqueueGroupId);
        var latestBatch = items.Where(item => item.GuildId == guildId)
            .OrderByDescending(item => item.Id)
            .Select(item => item.EnqueueGroupId)
            .Take(1);
        var records = await items.AsNoTracking()
            .Where(item => item.GuildId == guildId
                && (activeBatches.Contains(item.EnqueueGroupId)
                    || latestBatch.Contains(item.EnqueueGroupId)))
            .OrderBy(item => item.AddedAtUtc)
            .ThenBy(item => item.BatchPosition)
            .ThenBy(item => item.Id)
            .Select(QueueItemMapper.Projection)
            .ToListAsync(cancellationToken);

        var currentIndex = records.FindIndex(record => record.Id == currentId);

        if (currentIndex >= 0)
        {
            records[currentIndex] = records[currentIndex] with { State = QueueItemState.Playing };
        }

        return records;
    }

    /// <summary>Returns waiting and starting occurrences in queue order.</summary>
    public static async Task<IReadOnlyList<QueueItemRecord>> GetQueuedItemsAsync(
        IQueryable<GuildQueueItemEntity> items,
        ulong guildId,
        CancellationToken cancellationToken
    )
    {
        return await items.AsNoTracking()
            .Where(item => item.GuildId == guildId
                && (item.State == QueueItemState.Queued || item.State == QueueItemState.Starting))
            .OrderBy(item => item.Position)
            .ThenBy(item => item.Id)
            .Select(QueueItemMapper.Projection)
            .ToListAsync(cancellationToken);
    }
}
