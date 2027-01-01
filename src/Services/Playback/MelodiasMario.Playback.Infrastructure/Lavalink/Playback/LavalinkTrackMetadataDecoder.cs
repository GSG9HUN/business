using Lavalink4NET.Tracks;
using MelodiasMario.Playback.Core.PlaylistIntegration;

namespace MelodiasMario.Playback.Infrastructure.Lavalink.Playback;

/// <summary>Reads stored Lavalink identifiers without requiring a live node.</summary>
public sealed class LavalinkTrackMetadataDecoder : ITrackMetadataDecoder
{
    /// <inheritdoc />
    public DecodedTrack? Decode(string identifier)
    {
        try
        {
            var track = LavalinkTrack.Parse(identifier, null);
            return new DecodedTrack(
                track.Title,
                track.Author,
                track.Identifier,
                track.SourceName,
                track.Uri?.ToString(),
                track.ArtworkUri?.ToString(),
                track.Duration,
                track.IsSeekable,
                track.IsLiveStream
            );
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            // Historical queue and playlist rows can contain unsupported track encodings.
            return null;
        }
    }
}
