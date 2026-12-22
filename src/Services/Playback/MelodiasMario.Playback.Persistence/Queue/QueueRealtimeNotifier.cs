using MelodiasMario.Playback.Persistence.Messaging;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Persistence.Queue;

/// <summary>
/// Publishes queue realtime notifications within the caller&apos;s database transaction.
/// </summary>
internal static class QueueRealtimeNotifier
{
    private const string QueueUpdatesChannel = "queue_updates";

    /// <summary>
    /// Publishes a queue event within the caller&apos;s database transaction when relational notifications are supported.
    /// </summary>
    /// <remarks>The notification is part of the current PostgreSQL transaction and becomes observable on commit. This method does not commit the caller&apos;s transaction.</remarks>
    /// <param name = "dbContext">The caller&apos;s EF context, whose current transaction remains owned by the caller.</param>
    /// <param name = "guildId">The Discord guild whose persisted state is addressed.</param>
    /// <param name = "eventName">The shared realtime event name, or the documented default when omitted.</param>
    /// <param name = "cancellationToken">Cancels supported database work and retry backoff; owned rollback uses its own deadline.</param>
    /// <param name="payload">The optional payload for the queue update.</param>
    /// <returns>A task representing completion of the documented operation.</returns>
    /// <summary>
    /// Appends a queue mutation and its optional payload to the current transaction.
    /// </summary>
    public static Task NotifyQueueUpdatedAsync(DbContext dbContext, ulong guildId, string eventName, CancellationToken cancellationToken, object? payload = null)
    {
        return OutboxRepository.AppendAsync(
            db: dbContext,
            guildId: guildId,
            channel: QueueUpdatesChannel,
            eventName: eventName,
            command: null,
            cancellationToken: cancellationToken,
            payload: payload
        );
    }
}
