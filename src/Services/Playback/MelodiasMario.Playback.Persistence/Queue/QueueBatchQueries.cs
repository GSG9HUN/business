using MelodiasMario.Playback.Core.Queue.Models;
using MelodiasMario.Playback.Persistence.Queue.Entities;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Persistence.Queue;

/// <summary>Loads recent canonical batches and counts their members in one database query.</summary>
public static class QueueBatchQueries
{
    public static async Task<IReadOnlyList<PlaybackBatchRecord>> GetRecentAsync(
        IQueryable<PlaybackBatchEntity> batches, IQueryable<long> itemBatchIds, ulong guildId, int limit, CancellationToken cancellationToken)
    {
        return await batches.AsNoTracking()
            .Where(batch => batch.GuildId == guildId)
            .OrderByDescending(batch => batch.Id)
            .Take(Math.Clamp(limit, 1, 25))
            .Select(batch => new PlaybackBatchRecord(batch.Id, batch.CreatedAtUtc, batch.CompletedAtUtc,
                itemBatchIds.Count(id => id == batch.Id)))
            .ToListAsync(cancellationToken);
    }
}
