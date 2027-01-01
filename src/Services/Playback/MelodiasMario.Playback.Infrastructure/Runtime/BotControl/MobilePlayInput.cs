using Lavalink4NET.Rest.Entities.Tracks;
using MelodiasMario.Discovery.Contracts.Providers;
using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Search;

namespace MelodiasMario.Playback.Host.Runtime.BotControl;

/// <summary>
/// Parses and validates a mobile play query, URL, and optional provider override.
/// </summary>
/// <param name="Query">The query supplied for this operation.</param>
/// <param name="Url">The url supplied for this operation.</param>
/// <param name="SearchMode">The search mode supplied for this operation.</param>
public sealed record MobilePlayInput(string Query, Uri? Url, TrackSearchMode SearchMode)
{
    private const int MinimumQueryLength = 2;
    private const int MaximumQueryLength = 2048;

    private static readonly IReadOnlyDictionary<string, TrackSearchMode> Modes = new Dictionary<string, TrackSearchMode>(StringComparer.OrdinalIgnoreCase)
    {
        ["YouTube"] = TrackSearchMode.YouTube,
        ["YouTubeMusic"] = TrackSearchMode.YouTubeMusic,
        ["Spotify"] = TrackSearchMode.Spotify,
        ["SoundCloud"] = TrackSearchMode.SoundCloud,
        ["AppleMusic"] = TrackSearchMode.AppleMusic,
        ["Deezer"] = TrackSearchMode.Deezer,
        ["YandexMusic"] = TrackSearchMode.YandexMusic,
        ["Bandcamp"] = TrackSearchMode.Bandcamp,
        ["None"] = TrackSearchMode.None
    };

    /// <summary>Routes a validated seed to direct playback or search with the resolved Lavalink mode.</summary>
    internal Task<PlaybackStartResult> StartAsync(
        ILavaLinkService lavaLinkService,
        IDiscordChannel voiceChannel,
        IDiscordMessage message,
        string? requestedBy,
        CancellationToken cancellationToken
    ) => Url is { } url
        ? lavaLinkService.PlayAsyncUrl(voiceChannel, url, message, SearchMode, requestedBy, cancellationToken)
        : lavaLinkService.PlayAsyncQuery(voiceChannel, Query, message, SearchMode, requestedBy, cancellationToken);

    /// <summary>
    /// Validates supported input constraints and returns the parsed value only when valid.
    /// </summary>
    /// <param name="input">The input supplied for this operation.</param>
    /// <param name="searchMode">The search mode supplied for this operation.</param>
    /// <param name="resolver">The track search resolver service dependency used by this boundary.</param>
    /// <param name="result">The result supplied for this operation.</param>
    /// <returns>Whether the requested check or operation succeeded.</returns>
    public static bool TryParse(string input, string? searchMode, ITrackSearchResolverService resolver, out MobilePlayInput? result)
    {
        result = null;
        var query = input.Trim();

        if (query.Length is < MinimumQueryLength or > MaximumQueryLength
            || query.Any(char.IsControl))
        {
            return false;
        }

        var mode = resolver.ResolveSearchMode(query);

        if (!string.IsNullOrWhiteSpace(searchMode))
        {
            // Persisted clients may send the enum name or a known search prefix.
            var provider = MusicSearchProviders.Find(searchMode.Trim());

            if (provider is not null)
            {
                mode = resolver.ResolveSearchMode(provider.Id + ":query");
            }
            else if (!Modes.TryGetValue(searchMode.Trim(), out mode))
            {
                return false;
            }
        }

        var separator = query.IndexOf(':');

        if (separator > 0)
        {
            var prefix = query[..separator].ToLowerInvariant();

            if (MusicSearchProviders.Find(prefix) is not null
                || prefix is "spotify" or "soundcloud" or "youtube" or "youtubemusic" or "applemusic" or "deezer" or "yandexmusic" or "bandcamp")
            {
                query = query[(separator + 1)..].Trim();
            }
        }

        if (query.Length < 2)
        {
            return false;
        }

        if (Uri.TryCreate(query, UriKind.Absolute, out var url))
        {
            if (
                !MusicSearchProviders.All.Any(p => MusicSearchProviders.IsProviderUrl(p.Id, query)))
            {
                return false;
            }

            // Concrete identities must be resolved directly, never fed back into keyword search.
            result = new MobilePlayInput(query, url, TrackSearchMode.None);
        }
        else
        {
            result = new MobilePlayInput(query, null, mode);
        }

        return true;
    }
}
