namespace MelodiasMario.Domain.Playlists;

/// <summary>
/// Normalizes playlist names to 1–64 trimmed characters while rejecting carriage returns and line feeds.
/// </summary>
public static class PlaylistNameValidator
{
    private const int MaxLength = 64;

    /// <summary>
    /// Checks the trimmed name length and rejects embedded line breaks.
    /// </summary>
    /// <param name="playlistName">The trimmed playlist name.</param>
    /// <returns>Whether the name satisfies the existing naming rules.</returns>
    private static bool IsValid(string playlistName)
    {
        return playlistName.Length is >= 1 and <= MaxLength
            && !playlistName.Contains('\n')
            && !playlistName.Contains('\r');
    }

    /// <summary>
    /// Trims a playlist name and validates its length and line breaks.
    /// </summary>
    /// <param name="playlistName">The proposed name, which may be null.</param>
    /// <param name="normalizedName">The trimmed input, or empty for null, including when validation fails.</param>
    /// <returns>Whether the trimmed name satisfies the naming rules.</returns>
    public static bool TryNormalize(string? playlistName, out string normalizedName)
    {
        normalizedName = playlistName?.Trim() ?? string.Empty;

        return IsValid(normalizedName);
    }
}
