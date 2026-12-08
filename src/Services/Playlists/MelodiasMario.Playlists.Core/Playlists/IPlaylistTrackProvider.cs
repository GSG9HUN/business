using MelodiasMario.Playlists.Core.Playlists.Models;

namespace MelodiasMario.Playlists.Core.Playlists;

/// <summary>Returns null on provider rejection and an empty collection for a successful empty load.</summary>
public interface IPlaylistTrackProvider
{
    Task<IReadOnlyList<PlaylistTrackInput>?> LoadAsync(
        string source, bool firstOnly, CancellationToken cancellationToken);
}
