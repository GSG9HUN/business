using Lavalink4NET;
using Lavalink4NET.Rest.Entities.Tracks;
using MelodiasMario.Application.Discovery.Models;
using MelodiasMario.Application.Discovery.Ports;

namespace MelodiasMario.Infrastructure.Lavalink.Discovery;

/// <summary>Retains the bot's Spotify radio and YouTube search/mix provider behavior.</summary>
/// <param name="audio">The existing configured Lavalink audio service.</param>
public sealed class LavalinkRecommendationProvider(IAudioService audio) : IRecommendationProvider
{
    private const string SpotifySourceName = "spotify";
    private const string YouTubeSourceName = "youtube";
    private const string SpotifyMixPrefix = "sprec:mix:track:";
    private const string YouTubeWatchPrefix = "https://www.youtube.com/watch?v=";
    private const string YouTubeRadioSuffix = "&list=RD";

    /// <inheritdoc />
    public async Task<IEnumerable<DiscoveryTrack>?> LoadAsync(DiscoveryTrack seed, CancellationToken cancellationToken)
    {
        string? radio = null;

        if (string.Equals(seed.SourceName, SpotifySourceName, StringComparison.OrdinalIgnoreCase))
        {
            radio = SpotifyMixPrefix + seed.SourceIdentifier;
        }
        else
        {
            var youtube = seed;

            if (!string.Equals(seed.SourceName, YouTubeSourceName, StringComparison.OrdinalIgnoreCase))
            {
                var search = await audio.Tracks.LoadTracksAsync(
                    seed.Author + " " + seed.Title,
                    TrackSearchMode.YouTube,
                    cancellationToken: cancellationToken
                );
                youtube = search.Track is null ? null : LavalinkDiscoveryTrackCodec.Map(search.Track);
            }

            if (youtube is not null
                && string.Equals(youtube.SourceName, YouTubeSourceName, StringComparison.OrdinalIgnoreCase))
            {
                radio = YouTubeWatchPrefix + Uri.EscapeDataString(youtube.SourceIdentifier)
                    + YouTubeRadioSuffix + Uri.EscapeDataString(youtube.SourceIdentifier);
            }
        }

        if (radio is null)
        {
            return null;
        }

        var loaded = await audio.Tracks.LoadTracksAsync(radio, TrackSearchMode.None, cancellationToken: cancellationToken);
        return loaded.Tracks.Select(LavalinkDiscoveryTrackCodec.Map);
    }
}
