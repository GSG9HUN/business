using MelodiasMario.MobileGateway.Public.Responses.Playback;

namespace MelodiasMario.MobileGateway.Public.Realtime.Events;

/// <summary>
/// Carries an authoritative playback snapshot and its stream revision.
/// </summary>
public sealed record PlaybackSnapshotEvent(
    string GuildId,
    string EventName,
    DateTimeOffset UpdatedAtUtc,
    PlaybackStatusResponse Snapshot,
    long Version = 0,
    bool Reset = false,
    long? StreamVersion = null
);
