using MelodiasMario.MobileGateway.Public.Responses.Playback;

namespace MelodiasMario.MobileGateway.Public.Realtime.Events;

/// <summary>
/// Carries the playback snapshot payload sent to authorized mobile realtime subscribers.
/// </summary>
/// <param name="GuildId">The guild id value for this operation.</param>
/// <param name="EventName">The event name value for this operation.</param>
/// <param name="UpdatedAtUtc">The updated at utc value for this operation.</param>
/// <param name="Snapshot">The snapshot value for this operation.</param>
public sealed record PlaybackSnapshotEvent(
    string GuildId,
    string EventName,
    DateTimeOffset UpdatedAtUtc,
    PlaybackStatusResponse Snapshot,
    long Version = 0,
    bool Reset = false);
