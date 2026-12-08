using MelodiasMario.Playlists.Core.Playlists.Models;

namespace MelodiasMario.Playlists.Core.Playlists;

/// <summary>
/// A null preflight result permits loading. Writes recheck ownership, limits and command receipts
/// inside the transaction. Only a repeated command ID represents a replay.
/// </summary>
public interface IPlaylistTrackRepository
{
    Task<TrackChange?> CheckAppendAsync(PlaylistMutationTarget target, string? commandId, CancellationToken cancellationToken);

    Task<TrackChange?> CheckImportAsync(ulong guildId, string name, string? commandId, CancellationToken cancellationToken);

    Task<TrackChange> AppendAsync(PlaylistMutationTarget target, PlaylistTrackInput track, string? commandId, CancellationToken cancellationToken);

    Task<TrackChange> ImportAsync(ulong guildId, string name, IReadOnlyList<PlaylistTrackInput> tracks, string? commandId, CancellationToken cancellationToken);

    Task<TrackChangeStatus> RemoveAsync(PlaylistMutationTarget target, int orderNumber, CancellationToken cancellationToken);
}
