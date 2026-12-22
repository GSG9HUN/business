using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Persistence.Messaging;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playback.Persistence.Queue;

/// <summary>
/// Publishes playback realtime notifications within the caller&apos;s database transaction.
/// </summary>
public static class PlaybackRealtimeNotifier
{
    private const string PlaybackUpdatesChannel = "playback_state_updates";
    private const string AudioEffectsUpdatesChannel = "audio_effects_updates";
    private const string ServerSettingsUpdatesChannel = "server_settings_updates";

    /// <summary>
    /// Publishes a playback event through the current database transaction; non-relational test providers are skipped.
    /// </summary>
    /// <remarks>The notification is part of the current PostgreSQL transaction and becomes observable on commit. This method does not commit the caller&apos;s transaction.</remarks>
    /// <param name = "dbContext">The caller&apos;s EF context, whose current transaction remains owned by the caller.</param>
    /// <param name = "guildId">The Discord guild whose persisted state is addressed.</param>
    /// <param name = "eventName">The shared realtime event name, or the documented default when omitted.</param>
    /// <param name = "cancellationToken">Cancels supported database work and retry backoff; owned rollback uses its own deadline.</param>
    /// <param name="payload">Event payload that will be sent to the mobile user.</param>
    /// <returns>A task representing completion of the documented operation.</returns>
    public static Task NotifyPlaybackUpdatedAsync(
        DbContext dbContext,
        ulong guildId,
        string eventName,
        CancellationToken cancellationToken,
        object? payload = null)
    {
        return OutboxRepository.AppendAsync(
            db: dbContext,
            guildId: guildId,
            channel: PlaybackUpdatesChannel,
            eventName: eventName,
            command: null,
            cancellationToken: cancellationToken,
            payload: payload
        );
    }

    /// <summary>
    /// Publishes an audio effects change notification through the current database transaction; non-relational test providers are skipped.
    /// </summary>
    /// <remarks>The notification is part of the current PostgreSQL transaction and becomes observable on commit. This method does not commit the caller&apos;s transaction.</remarks>
    /// <param name = "dbContext">The caller&apos;s EF context, whose current transaction remains owned by the caller.</param>
    /// <param name = "guildId">The Discord guild whose persisted state is addressed.</param>
    /// <param name = "eventName">The shared realtime event name, or the documented default when omitted.</param>
    /// <param name = "cancellationToken">Cancels supported database work and retry backoff; owned rollback uses its own deadline.</param>
    /// <returns>A task representing completion of the documented operation.</returns>
    public static Task NotifyAudioEffectsUpdatedAsync(
        DbContext dbContext,
        ulong guildId,
        string eventName,
        CancellationToken cancellationToken)
    {
        return OutboxRepository.AppendAsync(dbContext, guildId, AudioEffectsUpdatesChannel, eventName, null,
            cancellationToken);
    }

    /// <summary>
    /// Publishes a server settings change notification through the current database transaction; non-relational test providers are skipped.
    /// </summary>
    /// <remarks>The notification is part of the current PostgreSQL transaction and becomes observable on commit. This method does not commit the caller&apos;s transaction.</remarks>
    /// <param name = "dbContext">The caller&apos;s EF context, whose current transaction remains owned by the caller.</param>
    /// <param name = "guildId">The Discord guild whose persisted state is addressed.</param>
    /// <param name = "cancellationToken">Cancels supported database work and retry backoff; owned rollback uses its own deadline.</param>
    /// <returns>A task representing completion of the documented operation.</returns>
    public static Task NotifyServerSettingsUpdatedAsync(
        DbContext dbContext,
        ulong guildId,
        CancellationToken cancellationToken)
    {
        return OutboxRepository.AppendAsync(dbContext, guildId, ServerSettingsUpdatesChannel,
            MobileRealtimeEventNames.ServerSettingsChanged, null, cancellationToken);
    }
}
