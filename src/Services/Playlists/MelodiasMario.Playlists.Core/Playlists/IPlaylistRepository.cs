using MelodiasMario.Playlists.Core.Playlists.Models;

namespace MelodiasMario.Playlists.Core.Playlists;

/// <summary>
/// Owns playlist metadata and ordered track reads. Creation must enforce uniqueness and
/// the current entitlement-dependent capacity atomically in the backing store.
/// </summary>
public interface IPlaylistRepository
{
    Task<bool> ExistsAsync(
        ulong guildId,
        string playlistName,
        CancellationToken cancellationToken);

    Task<PlaylistCreationResult> CreateEmptyAsync(
        ulong guildId,
        string playlistName,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<PlaylistSummary>> GetByGuildAsync(
        ulong guildId,
        CancellationToken cancellationToken);

    Task<PlaylistMetadata?> GetByGuildAndNameAsync(
        ulong guildId,
        string playlistName,
        CancellationToken cancellationToken);

    Task<PlaylistMetadata?> GetByIdAsync(
        long playlistId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<PlaylistTrack>> GetTracksAsync(
        long playlistId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<PlaylistTrack>> GetTracksForPlaylistsAsync(
        IReadOnlyCollection<long> playlistIds,
        CancellationToken cancellationToken);
}
