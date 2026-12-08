using MelodiasMario.Playlists.Core.Playlists.Models;

namespace MelodiasMario.Playlists.Core.Playlists.UseCases;

/// <summary>Materializes the entire provider result before opening the snapshot transaction.</summary>
public sealed class ImportPlaylistUseCase(
    IPlaylistTrackRepository playlistTrackRepository,
    IPlaylistTrackProvider playlistTrackProvider)
{
    public async Task<TrackChange> ExecuteAsync(
        ulong guildId, string? playlistName, string source, string? commandId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!PlaylistName.TryNormalize(playlistName, out var name))
        {
            return new TrackChange(TrackChangeStatus.InvalidPlaylistName);
        }

        if (!PlaylistSource.IsValid(source))
        {
            return new TrackChange(TrackChangeStatus.UnknownError);
        }

        var existing = await playlistTrackRepository.CheckImportAsync(guildId, name, commandId, cancellationToken);

        if (existing is not null)
        {
            return existing;
        }

        var tracks = await playlistTrackProvider.LoadAsync(source.Trim(), firstOnly: false, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        if (tracks is null || tracks.Count == 0)
        {
            return new TrackChange(TrackChangeStatus.NoTracksFound);
        }

        return await playlistTrackRepository.ImportAsync(guildId, name, tracks, commandId, cancellationToken);
    }
}
