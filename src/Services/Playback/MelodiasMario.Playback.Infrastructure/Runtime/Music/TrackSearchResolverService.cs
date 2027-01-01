using Lavalink4NET.Rest.Entities.Tracks;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Search;
using MelodiasMario.Playback.Host.Runtime.Configuration;
using Microsoft.Extensions.Options;

namespace MelodiasMario.Playback.Host.Runtime.Music;

/// <summary>
/// Selects a search provider from a prefix, URL, or configured default.
/// </summary>
/// <param name="options">The configured typed options consumed by this boundary.</param>
public sealed class TrackSearchResolverService(IOptions<SearchResolverOptions> options) : ITrackSearchResolverService
{

    /// <summary>
    /// Resolves an explicit provider prefix or URL, falling back to the configured default.
    /// </summary>
    /// <param name="input">The input supplied for this operation.</param>
    /// <returns>The value produced for the supplied operation context.</returns>
    public TrackSearchMode ResolveSearchMode(string input)
    {
        return SearchQueryMode.Resolve(input, options.Value.DefaultQueryMode) switch
        {
            "ytsearch" => TrackSearchMode.YouTube,
            "ytmsearch" => TrackSearchMode.YouTubeMusic,
            "scsearch" => TrackSearchMode.SoundCloud,
            "sptfy" => TrackSearchMode.Spotify,
            "amsearch" => TrackSearchMode.AppleMusic,
            "dzsearch" => TrackSearchMode.Deezer,
            "ymsearch" => TrackSearchMode.YandexMusic,
            "bcsearch" => TrackSearchMode.Bandcamp,
            _ => TrackSearchMode.None
        };
    }
}
