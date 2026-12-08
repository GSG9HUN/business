namespace MelodiasMario.Playlists.Core.Playlists.Models;

/// <summary>Free guild limits are inclusive and configuration values below one allow one item.</summary>
public sealed record PlaylistTrackLimits(int MaxPlaylists, int MaxTracks, int MaxImportedTracks)
{
    public bool CanAppend(int currentCount)
    {
        return currentCount < Math.Max(1, MaxTracks);
    }

    public TrackChange? CheckImport(int playlistCount, int trackCount)
    {
        if (playlistCount >= Math.Max(1, MaxPlaylists))
        {
            return new TrackChange(TrackChangeStatus.PlaylistLimitReached);
        }

        return trackCount > Math.Max(1, Math.Min(MaxImportedTracks, MaxTracks))
            ? new TrackChange(TrackChangeStatus.TrackLimitExceeded)
            : null;
    }
}
