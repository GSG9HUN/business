namespace MelodiasMario.MobileGateway.Public.Realtime.Publishing.Interface;

/// <summary>
/// Defines guild-scoped realtime snapshot and change notification publication.
/// </summary>
public interface IGuildRealtimePublisher
{
    /// <summary>
    /// Captures the current playback and queue state for a guild, returning a delegate that can be invoked to publish the captured state to authorized subscribers.
    /// </summary>
    /// <param name="guildId">The guild id value for this operation.</param>
    /// <param name="version">Guild outbox position for the published state.</param>
    /// <param name="recoverAll">Recover every active subscription after a durable gap.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <param name="playbackVersion">The version of the playback state.</param>
    /// <param name="queueVersion">The version of the queue state.</param>
    /// <returns>A task that completes when the operation and its required side effects finish.</returns>
    Task<Func<CancellationToken, Task>> CaptureAsync(ulong guildId, long version, bool recoverAll, CancellationToken cancellationToken, long playbackVersion = 0, long queueVersion = 0);

    /// <summary>
    /// Reads and publishes the current playback snapshot to authorized guild subscribers.
    /// </summary>
    /// <param name="guildId">The guild id value for this operation.</param>
    /// <param name="eventName">The event name value for this operation.</param>
    /// <param name="version">Guild outbox position for the published state.</param>
    /// <param name="payloadJson">The JSON payload for the playback event.</param>
    /// <param name="streamVersion">The version of the stream for the playback event.</param>
    /// <param name="originOperationId">ID of the operation that caused this change, if any.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>A task that completes when the operation and its required side effects finish.</returns>
    Task PublishPlaybackAsync(
        ulong guildId,
        string eventName,
        long version,
        string? payloadJson,
        long? streamVersion,
        string? originOperationId,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Publishes an authoritative queue snapshot or a smaller, contiguous change.
    /// </summary>
    /// <param name="guildId">The guild id value for this operation.</param>
    /// <param name="eventName">The event name value for this operation.</param>
    /// <param name="version">Guild outbox position for the published state.</param>
    /// <param name="streamVersion">The revision of the queue projection.</param>
    /// <param name="originOperationId">ID of the operation that caused this change, if any.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>A task that completes when the operation and its required side effects finish.</returns>
    Task PublishQueueAsync(
        ulong guildId,
        string eventName,
        long version,
        long? streamVersion,
        string? originOperationId,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Reads and publishes the current bot presence snapshot to authorized guild subscribers.
    /// </summary>
    /// <param name="guildId">The guild id value for this operation.</param>
    /// <param name="eventName">The event name value for this operation.</param>
    /// <param name="version">Guild outbox position for the published state.</param>
    /// <param name="originOperationId">ID of the operation that caused this change, if any.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>A task that completes when the operation and its required side effects finish.</returns>
    Task PublishGuildBotStatusAsync(
        ulong guildId,
        string eventName,
        long version,
        string? originOperationId,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Publishes an audio effects change notification to authorized guild subscribers.
    /// </summary>
    /// <param name="guildId">The guild id value for this operation.</param>
    /// <param name="eventName">The event name value for this operation.</param>
    /// <param name="version">Guild outbox position for the published state.</param>
    /// <param name="originOperationId">ID of the operation that caused this change, if any.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>A task that completes when the operation and its required side effects finish.</returns>
    Task PublishAudioEffectsAsync(
        ulong guildId,
        string eventName,
        long version,
        string? originOperationId,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Publishes a server settings change notification to authorized guild subscribers.
    /// </summary>
    /// <param name="guildId">The guild id value for this operation.</param>
    /// <param name="itemEventName">The event name value for this operation.</param>
    /// <param name="version">Guild outbox position for the published state.</param>
    /// <param name="originOperationId">ID of the operation that caused this change, if any.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>A task that completes when the operation and its required side effects finish.</returns>
    Task PublishServerSettingsAsync(
        ulong guildId,
        string itemEventName,
        long version,
        string? originOperationId,
        CancellationToken cancellationToken
    );
}
