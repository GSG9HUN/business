namespace MelodiasMario.Identity.Core.Profile.Models;

/// <summary>
/// Optional fields in a settings patch. Null means the existing value is retained.
/// </summary>
public sealed record ProfileSettingsPatch(
    string? LanguageCode,
    string? Theme,
    bool? HapticFeedbackEnabled,
    bool? SoundEffectsEnabled,
    bool? TelemetryEnabled);
