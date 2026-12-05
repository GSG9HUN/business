namespace MelodiasMario.Identity.Persistence.Profile;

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

    public bool HapticFeedbackEnabled
    {
        get;
        set;
    }

    public bool SoundEffectsEnabled
    {
        get;
        set;
    }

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
