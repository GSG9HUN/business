using MelodiasMario.MobileGateway.Public.Responses.Playback;
using MelodiasMario.MobileGateway.Public.Responses.Playlists;
using MelodiasMario.Playback.Contracts.QueueSnapshot.V1;

namespace MelodiasMario.MobileGateway.Mapping;

public sealed class TrackResponseMapper(IReadOnlyDictionary<string, TrackMetadata?> metadata)
{
    internal QueueTrackResponse? TryMapQueueTrack(string trackIdentifier, int position, string? requestedBy = null)
    {
        var track = TryParse(trackIdentifier);
        return track is null ? null : new QueueTrackResponse(position, track.Title, track.Author, ToDurationSeconds(track.Duration), track.Uri?.ToString() ?? string.Empty, track.ArtworkUri?.ToString(), requestedBy);
    }

    internal PlaybackTrackResponse? TryMapPlaybackTrack(string trackIdentifier, string? requestedBy = null)
    {
        var track = TryParse(trackIdentifier);
        return track is null ? null : new PlaybackTrackResponse(track.Title, track.Author, ToDurationSeconds(track.Duration), track.Uri?.ToString() ?? string.Empty, track.ArtworkUri?.ToString(), requestedBy)
        {
            IsSeekable = track.IsSeekable && !track.IsLiveStream && track.Duration > TimeSpan.Zero
        };
    }

    internal PlaylistTrackResponse? TryMapPlaylistTrack(PlaylistTrack trackRecord)
    {
        var track = TryParse(trackRecord.TrackIdentifier);
        return track is null
            ? null
            : new PlaylistTrackResponse(
                trackRecord.OrderNumber,
                track.Title,
                track.Author,
                ToDurationSeconds(track.Duration),
                trackRecord.TrackUri,
                track.ArtworkUri?.ToString());
    }

    internal string? FindPlaylistArtworkUri(IReadOnlyCollection<PlaylistTrack> tracks)
    {

        foreach (var track in tracks.OrderBy(track => track.OrderNumber))
        {
            var artworkUri = TryParse(track.TrackIdentifier)?.ArtworkUri?.ToString();

            if (!string.IsNullOrWhiteSpace(artworkUri))
            {
                return artworkUri;
            }
        }

        return null;
    }

    internal int SumDurations(IReadOnlyCollection<PlaylistTrack> tracks)
    {
        var totalSeconds = 0L;

        foreach (var track in tracks)
        {
            var parsedTrack = TryParse(track.TrackIdentifier);

            if (parsedTrack is null)
            {
                continue;
            }

            totalSeconds += ToDurationSeconds(parsedTrack.Duration);
        }

        return totalSeconds >= int.MaxValue ? int.MaxValue : (int)totalSeconds;
    }

    internal static int ToDurationSeconds(TimeSpan duration)
    {
        if (duration <= TimeSpan.Zero)
        {
            return 0;
        }

        return duration.TotalSeconds >= int.MaxValue ? int.MaxValue : (int)duration.TotalSeconds;
    }

    internal TrackMetadata? TryParse(string identifier) => metadata.GetValueOrDefault(identifier);
}
