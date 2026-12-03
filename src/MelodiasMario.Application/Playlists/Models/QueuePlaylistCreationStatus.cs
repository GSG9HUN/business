namespace MelodiasMario.Application.Playlists.Models;


/// <summary>Describes a queue snapshot playlist creation outcome.</summary>
public enum QueuePlaylistCreationStatus
{
    /// <summary>The snapshot was saved atomically.</summary>
    Created,
    /// <summary>The name is invalid.</summary>
    InvalidPlaylistName,
    /// <summary>The submitted snapshot arrays or occurrence identifiers are invalid.</summary>
    InvalidQueueSnapshot,
    /// <summary>An occurrence no longer belongs to the authorized guild snapshot.</summary>
    QueueSnapshotUnavailable,
    /// <summary>A supplied URL or captured track identity is invalid.</summary>
    InvalidSnapshotTrack,
    /// <summary>The playlist count limit was reached.</summary>
    PlaylistLimitReached,
    /// <summary>The guild already owns a playlist with that name.</summary>
    PlaylistAlreadyExists
}
