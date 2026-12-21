namespace MelodiasMario.MobileGateway.Public.Realtime.Events;

/// <summary>
/// Represents a realtime event that is published when audio effects are changed in a guild.
/// </summary>
/// <param name="GuildId">The ID of the guild where the audio effects were changed.</param>
/// <param name="EventName">The name of the event.</param>
/// <param name="UpdatedAtUtc">The UTC timestamp when the event was updated.</param>
public sealed record AudioEffectsRealtimeEvent(
    string GuildId,
    string EventName,
    DateTimeOffset UpdatedAtUtc,
    long Version = 0,
    bool Reset = false);
