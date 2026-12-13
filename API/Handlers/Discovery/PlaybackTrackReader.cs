using MelodiasMario.Playback.Core.DiscoveryIntegration;
using MelodiasMario.Playback.Core.Views;

namespace API.Handlers.Discovery;

/// <summary>Playback read adapter. A missing player never creates a guild or playback row.</summary>
public sealed class PlaybackTrackReader(IPlaybackView playback) : ICurrentTrackReader
{
    public async Task<TrackSeed?> CaptureAsync(ulong guildId, CancellationToken cancellationToken)
    {
        var encoded = (await playback.StateAsync(guildId, cancellationToken)).CurrentTrackIdentifier;
        if (encoded is null || DiscoveryTrackMapper.Parse(encoded) is not { } track)
        {
            return null;
        }

        return new TrackSeed(track.SourceName ?? string.Empty, track.Identifier, encoded, track.Title, track.Author, track.Uri?.ToString());
    }
}
