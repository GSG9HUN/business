using MelodiasMario.Playlists.Core.Playlists.Models;

namespace MelodiasMario.Playlists.Core.Playlists.UseCases;

/// <summary>Reads one guild-owned playlist by durable ID or normalized name.</summary>
public sealed class GetPlaylistSnapshotUseCase(IPlaylistSnapshotRepository playlistSnapshotRepository)
{
    public Task<StoredPlaylist?> ExecuteAsync(ulong guildId, long? playlistId, string? name, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (guildId == 0 || (playlistId is null) == (name is null) || playlistId <= 0
            || (name is not null && !PlaylistName.TryNormalize(name, out _)))
        {
            return Task.FromResult<StoredPlaylist?>(null);
        }

        return playlistSnapshotRepository.ReadAsync(guildId, playlistId, name?.Trim(), cancellationToken);
    }
}
