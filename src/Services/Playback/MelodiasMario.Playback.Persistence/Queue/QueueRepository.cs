using MelodiasMario.Playback.Core.Queue.Models;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Persistence.Queue;

/// <summary>Guild-scoped EF queries. The host supplies its mapped queue set and current occurrence.</summary>
public static class QueueRepository
{
    public static async Task<IReadOnlyList<QueueItemRecord>> GetSnapshotItemsAsync<TItem>(
        IQueryable<TItem> items, ulong guildId, IReadOnlyCollection<long> queueItemIds, CancellationToken cancellationToken)
        where TItem : class, IQueueItemRow
    {
        var entities = await items.AsNoTracking()
            .Where(item => item.GuildId == guildId && queueItemIds.Contains(item.Id))
            .ToListAsync(cancellationToken);
        return entities.Select(QueueItemMapper.ToRecord)
            .ToList();
    }

    public static async Task<IReadOnlyList<QueueItemRecord>> GetDisplayItemsAsync<TItem>(
        IQueryable<TItem> items, ulong guildId, long? currentId, CancellationToken cancellationToken)
        where TItem : class, IQueueItemRow
    {
        var activeBatches = items.Where(item => item.GuildId == guildId
                && (item.State == QueueItemState.Queued
                    || item.State == QueueItemState.Starting || item.State == QueueItemState.Playing
                    || item.Id == currentId))
            .Select(item => item.EnqueueGroupId);
        var latestBatch = items.Where(item => item.GuildId == guildId)
            .OrderByDescending(item => item.Id)
            .Select(item => item.EnqueueGroupId)
            .Take(1);
        var entities = await items.AsNoTracking()
            .Where(item => item.GuildId == guildId
                && (activeBatches.Contains(item.EnqueueGroupId)
            || latestBatch.Contains(item.EnqueueGroupId)))
            .OrderBy(item => item.AddedAtUtc)
            .ThenBy(item => item.BatchPosition)
            .ThenBy(item => item.Id)
            .ToListAsync(cancellationToken);
        return entities.Select(entity => entity.Id == currentId
                ? QueueItemMapper.ToRecord(entity) with
                {
                    State = QueueItemState.Playing
                }
                : QueueItemMapper.ToRecord(entity))
            .ToList();
    }

    public static async Task<IReadOnlyList<QueueItemRecord>> GetQueuedItemsAsync<TItem>(
        IQueryable<TItem> items, ulong guildId, CancellationToken cancellationToken)
        where TItem : class, IQueueItemRow
    {
        var entities = await items.AsNoTracking()
            .Where(item => item.GuildId == guildId
            && (item.State == QueueItemState.Queued
            || item.State == QueueItemState.Starting))
            .OrderBy(item => item.Position)
            .ThenBy(item => item.Id)
            .ToListAsync(cancellationToken);
        return entities.Select(QueueItemMapper.ToRecord)
            .ToList();
    }
}
