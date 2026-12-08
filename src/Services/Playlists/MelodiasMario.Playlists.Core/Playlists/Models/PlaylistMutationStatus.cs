namespace MelodiasMario.Playlists.Core.Playlists.Models;

/// <summary>Outcome of a catalog change after the host authorizes the guild.</summary>
public enum PlaylistMutationStatus
{
    Updated,
    InvalidName,
    InvalidArtwork,
    AlreadyExists,
    NotFound,
    TargetChanged
}
