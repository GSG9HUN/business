namespace MelodiasMario.MobileGateway.Public.Realtime.Events;

/// <summary>
/// Describes the complete repeat configuration of the current player.
/// </summary>
public sealed record RepeatModeDeltaEvent(
    string GuildId,
    string EventName,
    long Version,
    long StreamVersion,
    bool IsRepeating,
    bool IsRepeatingList
);
