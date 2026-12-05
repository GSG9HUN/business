namespace MelodiasMario.Identity.Core.Profile.Models;

/// <summary>
/// Stored application preferences and their last update time.
/// </summary>
public sealed record ProfileSettings(
    ulong DiscordUserId,
    string LanguageCode,
    string Theme,
    bool HapticFeedbackEnabled,
    bool SoundEffectsEnabled,
    bool TelemetryEnabled,
    DateTimeOffset UpdatedAtUtc);
