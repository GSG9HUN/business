namespace MelodiasMario.Identity.Api.Models;

/// <summary>A missing or null preference leaves the current value unchanged.</summary>
internal sealed record SettingsChange(
    string? LanguageCode,
    string? Theme,
    bool? HapticFeedbackEnabled,
    bool? SoundEffectsEnabled,
    bool? TelemetryEnabled
);
