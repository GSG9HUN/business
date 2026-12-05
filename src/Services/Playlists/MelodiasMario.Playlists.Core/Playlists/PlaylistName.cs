namespace MelodiasMario.Playlists.Core.Playlists;

/// <summary>
/// Normalizes a playlist name to one through 64 trimmed characters without line breaks.
/// </summary>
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
