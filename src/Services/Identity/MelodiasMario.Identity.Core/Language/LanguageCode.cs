namespace MelodiasMario.Identity.Core.Language;

/// <summary>
/// Supported language codes shared by guild language and mobile preferences.
/// </summary>
public static class LanguageCode
{
    public const int MaxLength = 10;
    public const string English = "en";
    public const string Hungarian = "hu";

    public const string SupportedValues = "en, hu";

    public static bool TryNormalize(string? value, out string normalized)
    {
        normalized = string.Empty;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var candidate = value.Trim().ToLowerInvariant();

        if (candidate.Length > MaxLength || candidate is not (English or Hungarian))
        {
            return false;
        }

        normalized = candidate;

        return true;
    }
}
