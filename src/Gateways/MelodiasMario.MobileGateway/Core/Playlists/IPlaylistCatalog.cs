using MelodiasMario.MobileGateway.Core.Playlists.Models;

namespace MelodiasMario.MobileGateway.Core.Playlists;

/// <summary>Reads the authorized guild catalog and persists captures through its owner.</summary>
public interface IPlaylistCatalog
{
    /// <summary>Returns the owner's playlist order and track counts.</summary>
    Task<IReadOnlyList<PlaylistSummary>> ListAsync(ulong guildId, CancellationToken cancellationToken);

    /// <summary>Returns tracks for the selected playlists in playback order.</summary>
    Task<PlaylistTrack[]> TracksAsync(ulong guildId, long[] ids, CancellationToken cancellationToken);

    /// <summary>Stores all occurrences under the original idempotency key.</summary>
    Task<(long? PlaylistId, string? ErrorCode)> SaveSnapshotAsync(
        ulong guildId,
        string requestId,
        string name,
        IReadOnlyList<QueueOccurrence> occurrences,
        CancellationToken cancellationToken
    );
}
