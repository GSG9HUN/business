using Lavalink4NET.Tracks;
using MelodiasMario.Application.Discovery.Models;
using MelodiasMario.Application.Discovery.Ports;

namespace MelodiasMario.Infrastructure.Lavalink.Discovery;

/// <summary>Maps existing Lavalink identities and metadata without introducing another serialization format.</summary>
public sealed class LavalinkDiscoveryTrackCodec : IDiscoveryTrackCodec
{
    /// <inheritdoc />
    public DiscoveryTrack Decode(string trackIdentifier)
    {
        return Map(LavalinkTrack.Parse(trackIdentifier, null)) with { TrackIdentifier = trackIdentifier };
    }

    /// <summary>Captures source metadata using the same serialized representation as the existing bot serializer.</summary>
    public static DiscoveryTrack Map(LavalinkTrack track)
    {
        return new DiscoveryTrack(
            track.ToString(),
            track.SourceName,
            track.Identifier,
            track.Title,
            track.Author,
            track.Uri,
            track.ArtworkUri,
            track.Duration,
            track.IsLiveStream
        );
    }

    /// <summary>Resolves the existing SDK playable identity using the original in-memory seed and caller token.</summary>
    public static async Task<string> GetPlayableIdentifierAsync(LavalinkTrack track, CancellationToken cancellationToken)
    {
        var playable = await track.GetPlayableTrackAsync(cancellationToken: cancellationToken);
        return playable.ToString();
    }
}
