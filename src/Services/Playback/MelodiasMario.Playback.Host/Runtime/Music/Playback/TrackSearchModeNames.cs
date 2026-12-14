using Lavalink4NET.Rest.Entities.Tracks;

namespace MelodiasMario.Playback.Host.Runtime.Music.Playback;

internal static class TrackSearchModeNames
{
    /// <summary>
    /// Converts the selected provider to its persisted source-search-mode representation.
    /// </summary>
    /// <param name="sourceSearchMode">The source search mode supplied for this operation.</param>
    /// <returns>The formatted, serialized, or resolved text value.</returns>
    internal static string? Serialize(TrackSearchMode? sourceSearchMode)
    {
        if (sourceSearchMode is null)
        {
            return null;
        }

        var mode = sourceSearchMode.Value;

        if (mode == TrackSearchMode.YouTube)
        {
            return nameof(TrackSearchMode.YouTube);
        }

        if (mode == TrackSearchMode.YouTubeMusic)
        {
            return nameof(TrackSearchMode.YouTubeMusic);
        }

        if (mode == TrackSearchMode.SoundCloud)
        {
            return nameof(TrackSearchMode.SoundCloud);
        }

        if (mode == TrackSearchMode.Spotify)
        {
            return nameof(TrackSearchMode.Spotify);
        }

        if (mode == TrackSearchMode.AppleMusic)
        {
            return nameof(TrackSearchMode.AppleMusic);
        }

        if (mode == TrackSearchMode.Deezer)
        {
            return nameof(TrackSearchMode.Deezer);
        }

        if (mode == TrackSearchMode.YandexMusic)
        {
            return nameof(TrackSearchMode.YandexMusic);
        }

        if (mode == TrackSearchMode.Bandcamp)
        {
            return nameof(TrackSearchMode.Bandcamp);
        }

        if (mode == TrackSearchMode.None)
        {
            return nameof(TrackSearchMode.None);
        }

        return null;
    }

    internal static bool TryParse(string? value, out TrackSearchMode mode)
    {
        switch (value?.Trim())
        {
            case nameof(TrackSearchMode.YouTube):
                mode = TrackSearchMode.YouTube;
                return true;
            case nameof(TrackSearchMode.YouTubeMusic):
                mode = TrackSearchMode.YouTubeMusic;
                return true;
            case nameof(TrackSearchMode.SoundCloud):
                mode = TrackSearchMode.SoundCloud;
                return true;
            case nameof(TrackSearchMode.Spotify):
                mode = TrackSearchMode.Spotify;
                return true;
            case nameof(TrackSearchMode.AppleMusic):
                mode = TrackSearchMode.AppleMusic;
                return true;
            case nameof(TrackSearchMode.Deezer):
                mode = TrackSearchMode.Deezer;
                return true;
            case nameof(TrackSearchMode.YandexMusic):
                mode = TrackSearchMode.YandexMusic;
                return true;
            case nameof(TrackSearchMode.Bandcamp):
                mode = TrackSearchMode.Bandcamp;
                return true;
            case nameof(TrackSearchMode.None):
                mode = TrackSearchMode.None;
                return true;
            default:
                mode = TrackSearchMode.None;
                return false;
        }
    }
}
