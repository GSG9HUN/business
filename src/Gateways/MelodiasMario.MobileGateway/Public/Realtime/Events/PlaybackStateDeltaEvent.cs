using System.Text.Json.Serialization;

namespace MelodiasMario.MobileGateway.Public.Realtime.Events;

/// <summary>
/// Describes a confirmed position or pause-state change for one playback attempt.
/// </summary>
/// <param name="GuildId">Guild receiving this event.</param>
/// <param name="EventName">Published business or lifecycle event name.</param>
/// <param name="Version">Outbox position for this guild.</param>
/// <param name="StreamVersion">Revision of the affected projection.</param>
/// <param name="PlaybackOperationId">Playback attempt to which this change applies.</param>
/// <param name="IsPaused">Whether playback is paused.</param>
/// <param name="PositionSeconds">Position in seconds.</param>
/// <param name="PositionUpdatedAtUtc">UTC timestamp of the position sample.</param>
/// <param name="OriginOperationId">Mobile operation that produced the change, absent for independent updates.</param>
public sealed record PlaybackStateDeltaEvent(
    string GuildId,
    string EventName,
    long Version,
    long StreamVersion,
    Guid PlaybackOperationId,
    bool IsPaused,
    int PositionSeconds,
    DateTimeOffset PositionUpdatedAtUtc,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? OriginOperationId = null
);
