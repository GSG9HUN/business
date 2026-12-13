using DC_bot.Entities.Playback;
using DC_bot.Entities.Queue;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Persistence.Database;

/// <summary>All queue and batch operations share one context and transaction with the host guild store.</summary>
public interface IQueueDbContext
{
    DbSet<GuildPlaybackStateEntity> GuildPlaybackStates
    {
        get;
    }
    DbSet<GuildQueueItemEntity> GuildQueueItems
    {
        get;
    }
    DbSet<PlaybackBatchEntity> PlaybackBatches
    {
        get;
    }
    DbSet<PlaybackBatchItemEntity> PlaybackBatchItems
    {
        get;
    }
    DbSet<GuildRepeatListItemEntity> GuildRepeatListItems
    {
        get;
    }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
    Task EnsureGuildExistsAsync(ulong guildId, CancellationToken cancellationToken);
    Task<bool> IsPremiumAsync(ulong guildId, CancellationToken cancellationToken);
}
