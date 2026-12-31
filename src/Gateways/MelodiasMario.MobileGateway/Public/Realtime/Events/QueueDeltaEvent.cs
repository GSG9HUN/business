using System.Text.Json.Serialization;

namespace MelodiasMario.MobileGateway.Public.Realtime.Events;

/// <summary>
/// Describes an incremental update to the waiting queue and display history.
/// </summary>
/// <param name="GuildId">Guild receiving this event.</param>
/// <param name="EventName">Published business or lifecycle event name.</param>
/// <param name="UpdatedAtUtc">UTC timestamp of the change.</param>
/// <param name="Version">Outbox position for this guild.</param>
/// <param name="StreamVersion">Revision of the affected projection.</param>
/// <param name="Tracks">Changes to the waiting queue.</param>
/// <param name="DisplayTracks">Changes to the displayed history.</param>
/// <param name="OriginOperationId">Mobile operation that produced the change, absent for independent updates.</param>
public sealed record QueueDeltaEvent(
    string GuildId,
    string EventName,
    DateTimeOffset UpdatedAtUtc,
    long Version,
    long StreamVersion,
    QueueListDelta Tracks,
    QueueListDelta DisplayTracks,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? OriginOperationId = null
);
