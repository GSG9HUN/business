namespace MelodiasMario.Playback.Core.Lifecycle.Models;

/// <summary>
/// Stores the guild's persistent voice preference independently of premium entitlement.
/// </summary>
public sealed record TwentyFourSevenSettingsRecord(
    bool IsEnabled,
    ulong? VoiceChannelId,
    ulong? TextChannelId);
