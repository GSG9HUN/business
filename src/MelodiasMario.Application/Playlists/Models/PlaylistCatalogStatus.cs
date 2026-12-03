namespace MelodiasMario.Application.Playlists.Models;


/// <summary>Describes the outcome of an authorized playlist catalog mutation.</summary>
public enum PlaylistCatalogStatus
{
    /// <summary>The mutation completed.</summary>
    Success,
    /// <summary>The supplied name is invalid.</summary>
    InvalidName,
    /// <summary>A guild playlist already uses the name.</summary>
    AlreadyExists,
    /// <summary>The configured playlist limit was reached.</summary>
    LimitReached,
    /// <summary>The playlist was removed before the mutation.</summary>
    NotFound,
    /// <summary>The supplied artwork URL is invalid.</summary>
    InvalidArtwork,
    /// <summary>The requested track number is invalid.</summary>
    InvalidTrackNumber,
    /// <summary>The requested track does not exist.</summary>
    TrackNotFound
}
