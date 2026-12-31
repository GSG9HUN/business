using System.Text.Json.Serialization;

namespace MelodiasMario.MobileGateway.Public.Realtime.Events;

/// <summary>Reports a change to the selected guild settings.</summary>
/// <param name="GuildId">Guild receiving this event.</param>
/// <param name="EventName">Published business or lifecycle event name.</param>
/// <param name="UpdatedAtUtc">UTC timestamp of the change.</param>
/// <param name="Version">Outbox position for this guild.</param>
/// <param name="Reset">True for a new baseline that produces no notification.</param>
/// <param name="OriginOperationId">Mobile operation that produced the change, absent for independent updates.</param>
public sealed record ServerSettingsRealtimeEvent(
    string GuildId,
    string EventName,
    DateTimeOffset UpdatedAtUtc,
    long Version = 0,
    bool Reset = false,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? OriginOperationId = null
);
