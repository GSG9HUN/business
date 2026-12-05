using MelodiasMario.Playlists.Core.Playlists;

namespace DC_bot.Validation;

/// <summary>
/// Compatibility entry point for the Playlists-owned naming rule.
/// </summary>
public static class PlaylistNameValidator
{
    public static bool TryNormalize(string? playlistName, out string normalizedName)
    {
        return PlaylistName.TryNormalize(playlistName, out normalizedName);
    }
}
