namespace MelodiasMario.Playback.Persistence.Messaging;

/// <summary>
/// Represents a committed playback outbox entry.
/// </summary>
/// <param name="Version">Outbox position for this guild.</param>
/// <param name="EventId">Unique identity of the committed outbox entry.</param>
/// <param name="Channel">Delivery channel for this event.</param>
/// <param name="EventName">Published business or lifecycle event name.</param>
/// <param name="CommandJson">Serialized lifecycle state of the command, if applicable.</param>
/// <param name="PayloadJson">Optional state delta as JSON.</param>
/// <param name="StreamVersion">Revision of the affected projection.</param>
/// <param name="OriginOperationId">Mobile operation that produced the business event, when available.</param>
public sealed record OutboxEntry(
    long Version,
    Guid EventId,
    string Channel,
    string EventName,
    string? CommandJson,
    string? PayloadJson,
    long? StreamVersion,
    string? OriginOperationId = null
);
