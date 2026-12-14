using MelodiasMario.MobileGateway.Services.Playback;

namespace MelodiasMario.MobileGateway.Handlers.Discovery;

public sealed class PlaybackTrackReader(PlaybackOwnerClient playback)
{
    public async Task<TrackSeed?> CaptureAsync(ulong guildId, CancellationToken cancellationToken)
    {
        var encoded = (await playback.StateAsync(guildId, cancellationToken)).CurrentTrackIdentifier;
        if (encoded is null || (await playback.DecodeAsync(guildId, [encoded], cancellationToken)).TryParse(encoded) is not { } track)
        {
            return null;
        }

        return new TrackSeed(track.SourceName ?? string.Empty, track.Identifier, encoded, track.Title, track.Author, track.Uri?.ToString());
    }
}
