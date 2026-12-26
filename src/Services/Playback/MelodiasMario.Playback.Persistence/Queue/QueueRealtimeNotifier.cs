using MelodiasMario.Playback.Core.Realtime;
using MelodiasMario.Playback.Persistence.Messaging;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Persistence.Queue;

/// <summary>Names queue mutations. Public track metadata is projected by the gateway.</summary>
internal static class QueueRealtimeNotifier
{
    private static Task PublishAsync(DbContext db, ulong guildId, string name, CancellationToken ct) =>
        OutboxRepository.AppendInvalidationAsync(db, guildId, "queue_updates", name, ct);

    internal static Task NotifyQueueItemsAddedAsync(DbContext db, ulong guildId, CancellationToken ct) =>
        PublishAsync(db, guildId, QueueEventNames.QueueItemsAdded, ct);

    internal static Task NotifyQueueItemRemovedAsync(DbContext db, ulong guildId, CancellationToken ct) =>
        PublishAsync(db, guildId, QueueEventNames.QueueItemRemoved, ct);

    internal static Task NotifyQueueItemMovedAsync(DbContext db, ulong guildId, CancellationToken ct) =>
        PublishAsync(db, guildId, QueueEventNames.QueueItemMoved, ct);

    internal static Task NotifyQueueShuffledAsync(DbContext db, ulong guildId, CancellationToken ct) =>
        PublishAsync(db, guildId, QueueEventNames.QueueShuffled, ct);

    internal static Task NotifyQueueItemClaimedAsync(DbContext db, ulong guildId, CancellationToken ct) =>
        PublishAsync(db, guildId, QueueEventNames.QueueItemClaimed, ct);

    internal static Task NotifyQueueClearedAsync(DbContext db, ulong guildId, CancellationToken ct) =>
        PublishAsync(db, guildId, QueueEventNames.QueueCleared, ct);

    internal static Task NotifyQueueSnapshotChangedAsync(DbContext db, ulong guildId, CancellationToken ct) =>
        PublishAsync(db, guildId, QueueEventNames.QueueSnapshotChanged, ct);
}
