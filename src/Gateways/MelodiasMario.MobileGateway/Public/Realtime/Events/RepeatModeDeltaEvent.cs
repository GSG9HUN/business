using System.Text.Json.Serialization;

namespace MelodiasMario.MobileGateway.Public.Realtime.Events;

/// <summary>
/// Describes the complete repeat configuration of the current player.
/// </summary>
/// <param name="GuildId">Guild receiving this event.</param>
/// <param name="EventName">Published business or lifecycle event name.</param>
/// <param name="Version">Outbox position for this guild.</param>
/// <param name="StreamVersion">Revision of the affected projection.</param>
/// <param name="IsRepeating">Whether the current item repeats.</param>
/// <param name="IsRepeatingList">Whether the queue repeats.</param>
/// <param name="OriginOperationId">Mobile operation that produced the change, absent for independent updates.</param>
public sealed record RepeatModeDeltaEvent(
    string GuildId,
    string EventName,
    long Version,
    long StreamVersion,
    bool IsRepeating,
    bool IsRepeatingList,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? OriginOperationId = null
);
