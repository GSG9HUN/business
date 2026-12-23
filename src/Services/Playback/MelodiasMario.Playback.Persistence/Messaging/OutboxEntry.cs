namespace MelodiasMario.Playback.Persistence.Messaging;

/// <summary>
/// Represents a committed playback outbox entry.
/// </summary>
public sealed record OutboxEntry(
    long Version,
    Guid EventId,
    string Channel,
    string EventName,
    string? CommandJson,
    string? PayloadJson,
    long? StreamVersion
);
