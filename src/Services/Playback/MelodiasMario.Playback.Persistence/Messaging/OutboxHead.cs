namespace MelodiasMario.Playback.Persistence.Messaging;

/// <summary>
/// Represents the guild revision and independently versioned snapshot streams.
/// </summary>
internal sealed record OutboxHead(
    long Version,
    long PlaybackVersion,
    long QueueVersion
);
