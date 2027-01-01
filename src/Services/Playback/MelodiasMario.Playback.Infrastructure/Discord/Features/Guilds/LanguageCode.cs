namespace MelodiasMario.Playback.Host.Discord.Features.Guilds;

internal static class LanguageCode
{
    internal static bool TryNormalize(string? value, out string language)
    {
        language = value?.Trim().ToLowerInvariant() ?? string.Empty;
        return language is "en" or "hu";
    }
}
