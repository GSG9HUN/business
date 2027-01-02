namespace MelodiasMario.Identity.Persistence.Profile;

/// <summary>Initializes optional settings to the same defaults as the Identity schema.</summary>
internal sealed class MobileAppUserSettingsEntity
{
    public ulong DiscordUserId
    {
        get;
        set;
    }

    public string LanguageCode
    {
        get;
        set;
    } = string.Empty;

    public string Theme
    {
        get;
        set;
    } = string.Empty;

    /// <summary>Enabled by default for a newly created mobile profile.</summary>
    public bool HapticFeedbackEnabled { get; set; } = true;

    /// <summary>Enabled by default for a newly created mobile profile.</summary>
    public bool SoundEffectsEnabled { get; set; } = true;

    public bool TelemetryEnabled
    {
        get;
        set;
    }

    public DateTimeOffset UpdatedAtUtc
    {
        get;
        set;
    }
}
