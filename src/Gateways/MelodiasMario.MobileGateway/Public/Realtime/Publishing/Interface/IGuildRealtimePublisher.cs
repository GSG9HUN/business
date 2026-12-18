namespace MelodiasMario.MobileGateway.Public.Realtime.Publishing.Interface;

/// <summary>
/// Defines guild-scoped realtime snapshot and change notification publication.
/// </summary>
public interface IGuildRealtimePublisher
{
    Task<Func<CancellationToken, Task>> CaptureAsync(ulong guildId, CancellationToken cancellationToken);


    /// <summary>
    /// Reads and publishes the current playback snapshot to authorized guild subscribers.
    /// </summary>
    /// <param name="guildId">The guild id value for this operation.</param>
    /// <param name="eventName">The event name value for this operation.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>A task that completes when the operation and its required side effects finish.</returns>
    Task PublishPlaybackAsync(ulong guildId, string eventName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads and publishes the current queue snapshot to authorized guild subscribers.
    /// </summary>
    /// <param name="guildId">The guild id value for this operation.</param>
    /// <param name="eventName">The event name value for this operation.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>A task that completes when the operation and its required side effects finish.</returns>
    Task PublishQueueAsync(ulong guildId, string eventName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads and publishes the current bot presence snapshot to authorized guild subscribers.
    /// </summary>
    /// <param name="guildId">The guild id value for this operation.</param>
    /// <param name="eventName">The event name value for this operation.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>A task that completes when the operation and its required side effects finish.</returns>
    Task PublishGuildBotStatusAsync(ulong guildId, string eventName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Publishes an audio effects change notification to authorized guild subscribers.
    /// </summary>
    /// <param name="guildId">The guild id value for this operation.</param>
    /// <param name="eventName">The event name value for this operation.</param>
    /// <param name="cancellationToken">Cancels the underlying I/O and waiting operations.</param>
    /// <returns>A task that completes when the operation and its required side effects finish.</returns>
    Task PublishAudioEffectsAsync(ulong guildId, string eventName, CancellationToken cancellationToken = default);
}
