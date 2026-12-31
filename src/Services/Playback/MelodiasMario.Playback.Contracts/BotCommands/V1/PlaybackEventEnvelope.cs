namespace MelodiasMario.Playback.Contracts.BotCommands.V1;

/// <summary>A committed playback change or a command lifecycle record.</summary>
/// <param name="EventId">Unique identity of the committed outbox entry.</param>
/// <param name="Version">Outbox position for this guild.</param>
/// <param name="Channel">Delivery channel for this event.</param>
/// <param name="EventName">Published business or lifecycle event name.</param>
/// <param name="Command">Owner-scoped command state on lifecycle events only.</param>
/// <param name="PayloadJson">Optional state delta as JSON.</param>
/// <param name="StreamVersion">Revision of the affected projection.</param>
/// <param name="OriginOperationId">Mobile operation that produced the business event, when available.</param>
public sealed record PlaybackEventEnvelope(
    Guid EventId,
    long Version,
    string Channel,
    string EventName,
    BotCommandContract? Command,
    string? PayloadJson,
    long? StreamVersion,
    string? OriginOperationId = null
);
