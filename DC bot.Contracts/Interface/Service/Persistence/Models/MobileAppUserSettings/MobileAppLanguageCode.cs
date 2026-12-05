using MelodiasMario.Identity.Core.Language;

namespace DC_bot.Interface.Service.Persistence.Models.MobileAppUserSettings;

/// <summary>
/// Compatibility names for the Identity-owned language rules.
/// </summary>
public static class MobileAppLanguageCode
{
    public const int MaxLength = LanguageCode.MaxLength;
    public const string English = LanguageCode.English;
    public const string Hungarian = LanguageCode.Hungarian;

    public static string SupportedValues
    {
        get
        {
            return LanguageCode.SupportedValues;
        }
    }

    public static bool TryNormalize(string? languageCode, out string normalized)
    {
        return LanguageCode.TryNormalize(languageCode, out normalized);
    }
}
