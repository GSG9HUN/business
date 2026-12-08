namespace MelodiasMario.Playlists.Core.Playlists.Models;

/// <summary>Preserves text searches and provider prefixes while validating explicit network URLs.</summary>
public static class PlaylistSource
{
    public static bool IsValid(string? input)
    {
        var value = input?.Trim();

        if (string.IsNullOrEmpty(value) || value.Any(char.IsControl) || value.StartsWith("//", StringComparison.Ordinal))
        {
            return false;
        }

        if (value.Contains("://", StringComparison.Ordinal)
            || value.StartsWith("http:", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith("https:", StringComparison.OrdinalIgnoreCase))
        {
            return Uri.TryCreate(value, UriKind.Absolute, out var uri)
                && uri.IsWellFormedOriginalString()
                && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
                && uri.Host.Length > 0 && uri.UserInfo.Length == 0;
        }

        return !Uri.TryCreate(value, UriKind.Absolute, out var reference)
            || reference.Scheme is "spotify" or "sptfy" or "scsearch" or "soundcloud"
                or "ytmsearch" or "youtubemusic" or "ytsearch" or "youtube" or "amsearch"
                or "applemusic" or "dzsearch" or "deezer" or "ymsearch" or "yandexmusic"
                or "bcsearch" or "bandcamp";
    }
}
