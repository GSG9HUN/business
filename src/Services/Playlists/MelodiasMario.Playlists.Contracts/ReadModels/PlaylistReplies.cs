namespace MelodiasMario.Playlists.Contracts.ReadModels;

public sealed record PlaylistTrack(
    long Id,
    long PlaylistId,
    int OrderNumber,
    string Source,
    string TrackIdentifier,
    string TrackUri);

public sealed record PlaylistSummary(
    long Id,
    ulong GuildId,
    string Name,
    int TrackCount,
    string? ArtworkUri);

public sealed record PlaylistMetadata(long Id, ulong GuildId, string Name, string? ArtworkUri);

public static class PlaylistName
{
    private const int MaxLength = 64;

    public static bool TryNormalize(string? playlistName, out string normalizedName)
    {
        normalizedName = playlistName?.Trim() ?? string.Empty;

        return normalizedName.Length is >= 1 and <= MaxLength
            && !normalizedName.Contains('\n')
            && !normalizedName.Contains('\r');
    }
}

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
