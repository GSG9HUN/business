using MelodiasMario.MobileGateway.Core.Discovery;
using MelodiasMario.MobileGateway.Services.Playback;

namespace MelodiasMario.MobileGateway.Handlers.Discovery;

/// <summary>Resolves the encoded current track through the Playback owner.</summary>
public sealed class PlaybackTrackReader(PlaybackOwnerClient playback) : ICurrentTrackReader
{
    /// <inheritdoc />
    public async Task<TrackSeed?> CaptureAsync(ulong guildId, CancellationToken cancellationToken)
    {
        var state = await playback.StateAsync(guildId, cancellationToken);

        if (state.CurrentTrackIdentifier is not { } encoded)
        {
            return null;
        }

        var metadata = await playback.DecodeTracksAsync(guildId, [encoded], cancellationToken);

        if (metadata.GetValueOrDefault(encoded) is not { } track)
        {
            return null;
        }

        return new TrackSeed(track.SourceName ?? string.Empty, track.Identifier, encoded, track.Title, track.Author, track.Uri);
    }
}
