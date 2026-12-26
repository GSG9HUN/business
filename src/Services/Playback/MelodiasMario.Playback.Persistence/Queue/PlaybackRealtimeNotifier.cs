using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Core.Realtime.Payloads;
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

    /// <summary>Only full snapshot operations may omit the typed state.</summary>
    internal static Task NotifySnapshotAsync(DbContext db, ulong guildId, string name, CancellationToken ct)
    {
        if (name is MobileRealtimeEventNames.VolumeChanged or MobileRealtimeEventNames.RepeatModeChanged
            or MobileRealtimeEventNames.PlaybackPaused or MobileRealtimeEventNames.PlaybackResumed
            or MobileRealtimeEventNames.PlaybackPositionChanged)
        {
            throw new ArgumentException("Use the typed notifier for this change.", nameof(name));
        }

        return OutboxRepository.AppendInvalidationAsync(db, guildId, PlaybackUpdatesChannel, name, ct);
    }

    internal static Task NotifyVolumeChangedAsync(DbContext db, ulong guildId, VolumeChangedPayload volume, CancellationToken ct) =>
        OutboxRepository.AppendVolumeAsync(db, guildId, volume, ct);

    internal static Task NotifyRepeatModeChangedAsync(DbContext db, ulong guildId, RepeatModeChangedPayload repeat, CancellationToken ct) =>
        OutboxRepository.AppendRepeatAsync(db, guildId, repeat, ct);

    internal static Task NotifyRestartedAsync(DbContext db, ulong guildId, PlaybackStateChangedPayload state, CancellationToken ct) =>
        OutboxRepository.AppendRestartAsync(db, guildId, state, ct);

    internal static Task NotifyPositionChangedAsync(DbContext db, ulong guildId, PlaybackStateChangedPayload state, CancellationToken ct) =>
        OutboxRepository.AppendPositionAsync(db, guildId, state, true, ct);

    internal static Task NotifyPauseStateChangedAsync(DbContext db, ulong guildId, PlaybackStateChangedPayload state, CancellationToken ct) =>
        OutboxRepository.AppendPositionAsync(db, guildId, state, false, ct);

    internal static Task NotifyAudioEffectsUpdatedAsync(DbContext db, ulong guildId, CancellationToken ct) =>
        OutboxRepository.AppendInvalidationAsync(db, guildId, AudioEffectsUpdatesChannel,
            MobileRealtimeEventNames.AudioEffectsChanged, ct);

    internal static Task NotifyAudioEffectPresetsUpdatedAsync(DbContext db, ulong guildId, CancellationToken ct) =>
        OutboxRepository.AppendInvalidationAsync(db, guildId, AudioEffectsUpdatesChannel,
            MobileRealtimeEventNames.AudioEffectPresetsChanged, ct);

    /// <summary>
    /// Publishes a server settings change notification through the current database transaction; non-relational test providers are skipped.
    /// </summary>
    /// <remarks>The notification is part of the current PostgreSQL transaction and becomes observable on commit. This method does not commit the caller&apos;s transaction.</remarks>
    /// <param name = "dbContext">The caller&apos;s EF context, whose current transaction remains owned by the caller.</param>
    /// <param name = "guildId">The Discord guild whose persisted state is addressed.</param>
    /// <param name = "cancellationToken">Cancels supported database work and retry backoff; owned rollback uses its own deadline.</param>
    /// <returns>A task representing completion of the documented operation.</returns>
    public static Task NotifyServerSettingsUpdatedAsync(DbContext dbContext, ulong guildId, CancellationToken cancellationToken)
    {
        return OutboxRepository.AppendInvalidationAsync(dbContext, guildId, ServerSettingsUpdatesChannel,
            MobileRealtimeEventNames.ServerSettingsChanged, cancellationToken);
    }
}
