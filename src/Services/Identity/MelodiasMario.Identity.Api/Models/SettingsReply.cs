namespace MelodiasMario.Identity.Api.Models;

/// <summary>Current mobile preferences and timestamp of the last change.</summary>
internal sealed record SettingsReply(
    ulong DiscordUserId,
    string LanguageCode,
    string Theme,
    bool HapticFeedbackEnabled,
    bool SoundEffectsEnabled,
    bool TelemetryEnabled,
    DateTimeOffset UpdatedAtUtc
);
