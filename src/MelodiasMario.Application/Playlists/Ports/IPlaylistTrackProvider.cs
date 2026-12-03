using MelodiasMario.Application.Playlists.Models;

namespace MelodiasMario.Application.Playlists.Ports;


/// <summary>Resolves provider inputs and decodes saved track metadata without exposing SDK types.</summary>
public interface IPlaylistTrackProvider
{
    /// <summary>Loads source tracks, preserving provider failure status and serialized identities.</summary>
    Task<PlaylistTrackLoadResult> LoadTracksAsync(
        string reference,
        string operationName,
        CancellationToken cancellationToken
    );


    /// <summary>Decodes a persisted identity, throwing when it cannot be restored.</summary>
    PlaylistTrackMetadata ReadMetadata(string identifier);
}
