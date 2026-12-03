using System.Text.Json;
using API.Services.MusicSearch;
using MelodiasMario.Application.Discovery.Models;
using MelodiasMario.Application.Discovery.Ports;

namespace MelodiasMario.Infrastructure.Lavalink.Discovery;

/// <summary>Retains mobile Discovery's bounded HTTP provider client, exact source-radio support and provider error contract.</summary>
/// <param name="client">The existing authenticated, bounded and timeout-aware Lavalink HTTP client.</param>
/// <param name="codec">Decodes existing encoded provider tracks.</param>
public sealed class HttpDiscoveryProvider(LavalinkSearchClient client, IDiscoveryTrackCodec codec)
    : ILyricsProvider, IRecommendationProvider
{
    private const string SpotifySourceName = "spotify";
    private const string YouTubeSourceName = "youtube";
    private const string SpotifyMixPrefix = "sprec:mix:track:";
    private const string YouTubeWatchPrefix = "https://www.youtube.com/watch?v=";
    private const string YouTubeRadioSuffix = "&list=RD";
    private const string LyricsRoute = "v4/lyrics?track=";
    private const string TracksRoute = "v4/loadtracks?identifier=";
    private const string DataProperty = "data";
    private const string TracksProperty = "tracks";
    private const string EncodedProperty = "encoded";

    /// <inheritdoc />
    public async Task<LyricsDocument?> GetAsync(string trackIdentifier, CancellationToken cancellationToken)
    {
        using var lyrics = await client.GetAsync(LyricsRoute + Uri.EscapeDataString(trackIdentifier), cancellationToken);
        return lyrics is null ? null : DiscoveryLyricsMapper.Map(lyrics.RootElement);
    }

    /// <inheritdoc />
    public async Task<IEnumerable<DiscoveryTrack>?> LoadAsync(DiscoveryTrack seed, CancellationToken cancellationToken)
    {
        var radio = seed.SourceName == SpotifySourceName ? SpotifyMixPrefix + seed.SourceIdentifier
            : seed.SourceName == YouTubeSourceName ? YouTubeWatchPrefix + Uri.EscapeDataString(seed.SourceIdentifier)
                + YouTubeRadioSuffix + Uri.EscapeDataString(seed.SourceIdentifier) : null;

        if (radio is null)
        {
            return null;
        }

        using var result = await client.GetAsync(TracksRoute + Uri.EscapeDataString(radio), cancellationToken);

        if (result is null || !result.RootElement.TryGetProperty(DataProperty, out var data))
        {
            return [];
        }

        var entries = data.ValueKind == JsonValueKind.Array ? data
            : data.ValueKind == JsonValueKind.Object && data.TryGetProperty(TracksProperty, out var playlist) ? playlist : default;
        return entries.ValueKind == JsonValueKind.Array ? ReadTracks(entries.Clone()) : [];
    }

    /// <summary>Preserves lazy entry inspection so entries beyond the accepted HTTP limit are not decoded or validated.</summary>
    private IEnumerable<DiscoveryTrack> ReadTracks(JsonElement entries)
    {
        foreach (var entry in entries.EnumerateArray())
        {
            if (!entry.TryGetProperty(EncodedProperty, out var encoded)
                || encoded.ValueKind != JsonValueKind.String)
            {
                continue;
            }

            DiscoveryTrack? track;

            try
            {
                track = codec.Decode(encoded.GetString()!);
            }
            catch (Exception)
            {
                track = null;
            }

            if (track is not null)
            {
                yield return track;
            }
        }
    }
}
