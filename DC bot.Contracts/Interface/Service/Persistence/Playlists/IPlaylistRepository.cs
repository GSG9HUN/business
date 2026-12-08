using DC_bot.Interface.Service.Persistence.Models.Playlists;

namespace DC_bot.Interface.Service.Persistence.Playlists;

/// <summary>
/// Defines shared storage operations for playlist repository, including caller cancellation and immutable result contracts.
/// </summary>
public interface IPlaylistRepository
{

    /// <summary>Creates ordered playlist metadata and tracks atomically, returning null when the guild cap is reached.</summary>
    Task<long?> CreateSnapshotAsync(
        ulong guildId,
        string playlistName,
        IReadOnlyList<PlaylistTrackCreateRecord> tracks,
        int maxPlaylists,
        int maxTracks,
        CancellationToken cancellationToken);

    /// <summary>Sets a custom cover or clears it to restore automatic source artwork.</summary>
    Task<bool> SetArtworkAsync(ulong guildId, long playlistId, string? expectedName, string? artworkUri, CancellationToken cancellationToken);

    /// <summary>
    /// Reads the guild-owned playlist with the requested stored name.
    /// </summary>
    /// <param name = "guildId">The Discord guild whose persisted state is addressed.</param>
    /// <param name = "playlistName">The stored guild-owned playlist name.</param>
    /// <param name = "cancellationToken">Cancels supported database work and retry backoff; owned rollback uses its own deadline.</param>
    /// <returns>The matching value, or null when no value satisfies the documented lookup.</returns>
    Task<PlaylistRecord?> GetByGuildAndNameAsync(ulong guildId, string playlistName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads a queue item or playlist by its durable database identifier.
    /// </summary>
    /// <param name = "playlistId">The durable playlist identifier.</param>
    /// <param name = "cancellationToken">Cancels supported database work and retry backoff; owned rollback uses its own deadline.</param>
    /// <returns>The matching value, or null when no value satisfies the documented lookup.</returns>
    Task<PlaylistRecord?> GetByIdAsync(long playlistId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists the guild&apos;s saved playlists with their persisted track counts.
    /// </summary>
    /// <param name = "guildId">The Discord guild whose persisted state is addressed.</param>
    /// <param name = "cancellationToken">Cancels supported database work and retry backoff; owned rollback uses its own deadline.</param>
    /// <returns>The matching records in the documented order, or an empty collection when none match.</returns>
    Task<IReadOnlyList<PlaylistSummaryRecord>> GetByGuildAsync(ulong guildId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks whether the guild already owns a playlist with the specified name.
    /// </summary>
    /// <param name = "guildId">The Discord guild whose persisted state is addressed.</param>
    /// <param name = "playlistName">The stored guild-owned playlist name.</param>
    /// <param name = "cancellationToken">Cancels supported database work and retry backoff; owned rollback uses its own deadline.</param>
    /// <returns>True when the documented check or conditional mutation succeeds; otherwise false.</returns>
    Task<bool> ExistsAsync(ulong guildId, string playlistName, CancellationToken cancellationToken = default);

    /// <summary>Deletes only the resolved playlist, checking the original name for named commands.</summary>
    Task<bool> DeleteAsync(ulong guildId, long playlistId, string? expectedName, CancellationToken cancellationToken);

    /// <summary>Renames only the resolved playlist, checking the original name for named commands.</summary>
    Task<bool> RenameAsync(ulong guildId, long playlistId, string? expectedName, string newName, CancellationToken cancellationToken);

    /// <summary>
    /// Creates a guild-owned empty playlist and returns its durable identifier, reporting duplicate-name conflicts.
    /// </summary>
    /// <param name = "guildId">The Discord guild whose persisted state is addressed.</param>
    /// <param name = "playlistName">The stored guild-owned playlist name.</param>
    /// <param name = "cancellationToken">Cancels supported database work and retry backoff; owned rollback uses its own deadline.</param>
    /// <returns>A task yielding the persisted or mapped result described above.</returns>
    Task<long> CreatePlaylistAsync(ulong guildId, string playlistName, CancellationToken cancellationToken = default);
}
