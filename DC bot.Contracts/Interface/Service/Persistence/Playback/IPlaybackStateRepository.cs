using DC_bot.Interface.Service.Persistence.Models.Playback;

namespace DC_bot.Interface.Service.Persistence.Playback;

/// <summary>
/// Defines shared storage operations for playback state repository, including caller cancellation and immutable result contracts.
/// </summary>
public interface IPlaybackStateRepository
{

    /// <summary>Projects live votes only while the expected queue item is current; null invalidates the projection.</summary>
    /// <param name="guildId">Guild whose voting status is published.</param>
    /// <param name="queueItemId">Expected currently playing queue item.</param>
    /// <param name="count">Eligible vote count, or null when voting is unavailable.</param>
    /// <param name="required">Required listener threshold, or null alongside count.</param>
    /// <param name="cancellationToken">Cancels the database transaction and notification.</param>
    Task SetSkipVotesAsync(
        ulong guildId,
        long queueItemId,
        int? count,
        int? required,
        CancellationToken cancellationToken = default);


    /// <summary>Publishes an authoritative filter map without changing output volume or playback identity.</summary>
    /// <param name="guildId">The guild owning the player.</param>
    /// <param name="audioEffectsJson">Serialized confirmed filter map, or null to invalidate it.</param>
    /// <param name="cancellationToken">Cancels persistence and notification.</param>
    Task SetAudioEffectsAsync(ulong guildId, string? audioEffectsJson, CancellationToken cancellationToken = default);


    /// <summary>Stores acknowledged output volume without changing playback position and publishes a snapshot update.</summary>
    /// <param name="guildId">Guild owning the current player.</param>
    /// <param name="volumePercent">Confirmed output percentage in the inclusive range 0-200.</param>
    /// <param name="cancellationToken">Cancels the database transaction and notification.</param>
    /// <returns>Completion of the persisted volume change.</returns>
    Task SetVolumePercentAsync(ulong guildId, int volumePercent, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the guild playback state or mobile-user settings, creating documented defaults when missing.
    /// </summary>
    /// <param name = "guildId">The Discord guild whose persisted state is addressed.</param>
    /// <param name = "cancellationToken">Cancels supported database work and retry backoff; owned rollback uses its own deadline.</param>
    /// <returns>A task yielding the persisted or mapped result described above.</returns>
    Task<PlaybackStateRecord> GetOrCreateAsync(ulong guildId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists repeat flags while retaining unrelated playback state and publishes the selected realtime event.
    /// </summary>
    /// <param name = "guildId">The Discord guild whose persisted state is addressed.</param>
    /// <param name = "isRepeating">Whether single-track repetition is enabled.</param>
    /// <param name = "isRepeatingList">Whether canonical-list repetition is enabled.</param>
    /// <param name = "cancellationToken">Cancels supported database work and retry backoff; owned rollback uses its own deadline.</param>
    /// <returns>A task representing completion of the documented operation.</returns>
    Task SetRepeatStateAsync(ulong guildId, bool isRepeating, bool isRepeatingList, CancellationToken cancellationToken = default) => SetRepeatStateAsync(guildId, isRepeating, isRepeatingList, realtimeEventName: null, cancellationToken);

    /// <summary>
    /// Persists repeat flags while retaining unrelated playback state and publishes the selected realtime event.
    /// </summary>
    /// <param name = "guildId">The Discord guild whose persisted state is addressed.</param>
    /// <param name = "isRepeating">Whether single-track repetition is enabled.</param>
    /// <param name = "isRepeatingList">Whether canonical-list repetition is enabled.</param>
    /// <param name = "realtimeEventName">The shared realtime event name, or the documented default when omitted.</param>
    /// <param name = "cancellationToken">Cancels supported database work and retry backoff; owned rollback uses its own deadline.</param>
    /// <returns>A task representing completion of the documented operation.</returns>
    Task SetRepeatStateAsync(
        ulong guildId,
        bool isRepeating,
        bool isRepeatingList,
        string? realtimeEventName = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists or clears current-track identity and its queue-item relationship, publishing the selected track event.
    /// </summary>
    /// <param name = "guildId">The Discord guild whose persisted state is addressed.</param>
    /// <param name = "trackIdentifier">The encoded source-track identity stored independently of any runtime player.</param>
    /// <param name = "queueItemId">The durable queue-item identifier, when a specific item is required.</param>
    /// <param name = "cancellationToken">Cancels supported database work and retry backoff; owned rollback uses its own deadline.</param>
    /// <returns>A task representing completion of the documented operation.</returns>
    Task SetCurrentTrackAsync(
        ulong guildId,
        string? trackIdentifier,
        long? queueItemId,
        CancellationToken cancellationToken = default) => SetCurrentTrackAsync(guildId, trackIdentifier, queueItemId, realtimeEventName: null, cancellationToken);

    /// <summary>
    /// Persists or clears current-track identity and its queue-item relationship, publishing the selected track event.
    /// </summary>
    /// <param name = "guildId">The Discord guild whose persisted state is addressed.</param>
    /// <param name = "trackIdentifier">The encoded source-track identity stored independently of any runtime player.</param>
    /// <param name = "queueItemId">The durable queue-item identifier, when a specific item is required.</param>
    /// <param name = "realtimeEventName">The shared realtime event name, or the documented default when omitted.</param>
    /// <param name = "cancellationToken">Cancels supported database work and retry backoff; owned rollback uses its own deadline.</param>
    /// <returns>A task representing completion of the documented operation.</returns>
    Task SetCurrentTrackAsync(
        ulong guildId,
        string? trackIdentifier,
        long? queueItemId,
        string? realtimeEventName = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists playback position and pause state and publishes the selected playback event.
    /// </summary>
    /// <param name = "guildId">The Discord guild whose persisted state is addressed.</param>
    /// <param name = "position">The position value used by this storage contract.</param>
    /// <param name = "isPaused">The is paused value used by this storage contract.</param>
    /// <param name = "cancellationToken">Cancels supported database work and retry backoff; owned rollback uses its own deadline.</param>
    /// <returns>A task representing completion of the documented operation.</returns>
    Task SetPlaybackPositionAsync(ulong guildId, TimeSpan position, bool isPaused, CancellationToken cancellationToken = default) => SetPlaybackPositionAsync(guildId, position, isPaused, realtimeEventName: null, cancellationToken);

    /// <summary>
    /// Persists playback position and pause state and publishes the selected playback event.
    /// </summary>
    /// <param name = "guildId">The Discord guild whose persisted state is addressed.</param>
    /// <param name = "position">The position value used by this storage contract.</param>
    /// <param name = "isPaused">The is paused value used by this storage contract.</param>
    /// <param name = "realtimeEventName">The shared realtime event name, or the documented default when omitted.</param>
    /// <param name = "cancellationToken">Cancels supported database work and retry backoff; owned rollback uses its own deadline.</param>
    /// <returns>A task representing completion of the documented operation.</returns>
    Task SetPlaybackPositionAsync(
        ulong guildId,
        TimeSpan position,
        bool isPaused,
        string? realtimeEventName = null,
        CancellationToken cancellationToken = default);
    
    /// <summary>Invalidates filter snapshots after the process-local player checkpoints have been lost.</summary>
    /// <param name="cancellationToken">Cancels the database operation.</param>
    /// <returns>Completion of snapshot invalidation.</returns>
    Task InvalidateAllAudioEffectsAsync(CancellationToken cancellationToken = default);
}
