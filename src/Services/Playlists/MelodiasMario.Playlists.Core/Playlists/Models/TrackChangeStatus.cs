namespace MelodiasMario.Playlists.Core.Playlists.Models;

public enum TrackChangeStatus
{
    Added,
    Saved,
    Removed,
    InvalidPlaylistName,
    InvalidSongUrl,
    PlaylistDoesNotExist,
    AlreadyExists,
    PlaylistLimitReached,
    TrackLimitReached,
    TrackLimitExceeded,
    InvalidTrackNumber,
    SongNotFound,
    NoTracksFound,
    UnknownError
}
