using System.Text.Json.Serialization;
using MelodiasMario.MobileGateway.Public.Responses.Playback;

namespace MelodiasMario.MobileGateway.Public.Realtime.Events;

/// <summary>
/// Carries an authoritative playback snapshot and its stream revision.
/// </summary>
/// <param name="GuildId">Guild receiving this event.</param>
/// <param name="EventName">Published business or lifecycle event name.</param>
/// <param name="UpdatedAtUtc">UTC timestamp of the change.</param>
/// <param name="Snapshot">Complete state of the affected projection.</param>
/// <param name="Version">Outbox position for this guild.</param>
/// <param name="Reset">True for a new baseline that produces no notification.</param>
/// <param name="StreamVersion">Revision of the affected projection.</param>
/// <param name="OriginOperationId">Mobile operation that produced the change, absent for independent updates.</param>
public sealed record PlaybackSnapshotEvent(
    string GuildId,
    string EventName,
    DateTimeOffset UpdatedAtUtc,
    PlaybackStatusResponse Snapshot,
    long Version = 0,
    bool Reset = false,
    long? StreamVersion = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? OriginOperationId = null
);
