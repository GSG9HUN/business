using MelodiasMario.Identity.Core.Profile;

namespace DC_bot.Interface.Service.Persistence.Models.MobileAppUserSettings;

/// <summary>
/// Compatibility names for the Identity-owned theme rules.
/// </summary>
public static class MobileAppTheme
{
    public const string Dark = ProfileTheme.Dark;
    public const string Light = ProfileTheme.Light;
    public const string System = ProfileTheme.System;

    public static bool IsValid(string value)
    {
        return ProfileTheme.IsValid(value);
    }

    public static string? Normalize(string? value)
    {
        return ProfileTheme.Normalize(value);
    }
}
