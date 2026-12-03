namespace MelodiasMario.Validation;

/// <summary>Preserves the former source namespace while delegating playlist rules to Domain.</summary>
public static class PlaylistNameValidator
{
    /// <summary>Normalizes a playlist name using the canonical Domain rule.</summary>
    /// <param name="playlistName">The proposed name.</param>
    /// <param name="normalizedName">The trimmed input, including when validation fails.</param>
    /// <returns>Whether the trimmed name is valid.</returns>
    public static bool TryNormalize(string? playlistName, out string normalizedName)
    {
        return Domain.Playlists.PlaylistNameValidator.TryNormalize(playlistName, out normalizedName);
    }
}
