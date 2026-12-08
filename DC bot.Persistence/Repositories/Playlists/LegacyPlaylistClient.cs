using System.Collections.Immutable;
using MelodiasMario.Playback.Core.PlaylistIntegration;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Core.Playlists.UseCases;

namespace DC_bot.Repositories.Playlists;

/// <summary>In-process transport until the Playlists database and internal endpoint are provisioned.</summary>
public sealed class LegacyPlaylistClient(
    CreatePlaylistFromSnapshotUseCase createPlaylistFromSnapshotUseCase,
    GetPlaylistSnapshotUseCase getPlaylistSnapshotUseCase) : IPlaylistClient
{
    public async Task<SnapshotSaveResult> CreateAsync(QueueSnapshot snapshot, CancellationToken cancellationToken)
    {
        var request = new PlaylistSnapshot(snapshot.GuildId, snapshot.UserId, snapshot.RequestId, snapshot.Name,
            snapshot.Tracks.Select(track => new SnapshotTrack(track.OccurrenceId, track.Identifier, track.Url)).ToImmutableArray());
        var result = await createPlaylistFromSnapshotUseCase.ExecuteAsync(request, cancellationToken);

        return new SnapshotSaveResult(result.PlaylistId, result.ErrorCode);
    }

    public async Task<OrderedPlaylist?> ReadAsync(PlaylistSelection selection, CancellationToken cancellationToken)
    {
        var playlist = await getPlaylistSnapshotUseCase.ExecuteAsync(
            selection.GuildId, selection.PlaylistId, selection.Name, cancellationToken);

        return playlist is null ? null : new OrderedPlaylist(playlist.GuildId, playlist.PlaylistId, playlist.Name,
            playlist.Tracks.Select(track => new OrderedTrack(track.OrderNumber, track.Source,
                track.TrackIdentifier, track.TrackUri)).ToImmutableArray());
    }
}
