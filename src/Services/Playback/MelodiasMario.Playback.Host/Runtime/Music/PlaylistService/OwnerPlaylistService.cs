using MelodiasMario.Playback.Core.PlaylistIntegration.UseCases;
using MelodiasMario.Playback.Host.Discord.Features.Playlists.Presentation;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.PlaylistServiceInterface;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.PlaylistServiceInterface.Models;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Tracks;
using MelodiasMario.Playback.Infrastructure.Clients.Playlists;
using MelodiasMario.Playlists.Contracts.Catalog;
using MelodiasMario.Playlists.Contracts.ReadModels;

namespace MelodiasMario.Playback.Host.Runtime.Music.PlaylistService;

/// <summary>Maps the playlist owner's responses to the existing Discord and queued command results.</summary>
internal sealed class OwnerPlaylistService(
    PlaylistCatalogClient catalog, LoadPlaylistUseCase load, ITrackSerializer serializer,
    OwnerTrackProvider trackProvider, ILogger<OwnerPlaylistService> logger) : IPlaylistService, IQueuedPlaylistWriter
{
    public Task<ListPlaylistsResult> ListPlaylistsAsync(ulong guildId, CancellationToken ct) =>
        RunAsync(async () =>
        {
            var items = await catalog.ListAsync(guildId, ct);
            return new ListPlaylistsResult(items.Length == 0 ? ListPlaylistsStatus.NoPlaylists : ListPlaylistsStatus.Listed,
                items.Select(item => new PlaylistSummaryDto(item.Name, item.TrackCount)).ToArray());
        }, new ListPlaylistsResult(ListPlaylistsStatus.UnknownError, []), ct);

    public Task<LoadPlaylistResult> LoadPlaylistAsync(ulong guildId, ulong userId, string name, CancellationToken ct) =>
        RunAsync(async () =>
        {
            if (!PlaylistName.TryNormalize(name, out var normalized))
            {
                return new LoadPlaylistResult(LoadPlaylistStatus.InvalidPlaylistName, null);
            }

            var playlist = await load.ExecuteAsync(new(guildId, userId, null, normalized), ct);
            if (playlist is null || playlist.Tracks.IsEmpty)
            {
                return new LoadPlaylistResult(playlist is null ? LoadPlaylistStatus.NotFound : LoadPlaylistStatus.EmptyPlaylist, null);
            }

            var tracks = playlist.Tracks.Select(t => new PlaylistTrackDto(t.OrderNumber, t.Source, t.TrackIdentifier, t.TrackUri));
            return new LoadPlaylistResult(LoadPlaylistStatus.Loaded, new PlaylistDto(playlist.Name, tracks.ToArray()));
        }, new LoadPlaylistResult(LoadPlaylistStatus.UnknownError, null), ct);

    public Task<ViewPlaylistResult> ViewPlaylistAsync(ulong guildId, string name, CancellationToken ct) =>
        RunAsync(async () =>
        {
            if (!PlaylistName.TryNormalize(name, out var normalized))
            {
                return new ViewPlaylistResult(ViewPlaylistStatus.InvalidPlaylistName, normalized, []);
            }
            var target = await catalog.FindAsync(guildId, normalized, ct);
            if (target is null)
            {
                return new ViewPlaylistResult(ViewPlaylistStatus.PlaylistDoesNotExist, normalized, []);
            }

            var rows = await catalog.TracksAsync(target, ct);
            var tracks = new List<PlaylistViewTrackDto>();
            foreach (var row in rows)
            {
                try
                {
                    var track = serializer.Deserialize(row.TrackIdentifier);
                    tracks.Add(new(row.OrderNumber, track.Title, track.Author, track.Duration, row.TrackUri));
                }
                catch (Exception error)
                {
                    logger.LogWarning(error, "Unable to decode playlist track {Id}", row.Id);
                }
            }

            var status = rows.Length == 0 ? ViewPlaylistStatus.EmptyPlaylist
                : tracks.Count == 0 ? ViewPlaylistStatus.UnknownError : ViewPlaylistStatus.Viewed;
            return new ViewPlaylistResult(status, target.Name, tracks);
        }, new ViewPlaylistResult(ViewPlaylistStatus.UnknownError, name, []), ct);

    public Task<CreatePlaylistResult> CreatePlaylistAsync(ulong guildId, string name, CancellationToken ct) =>
        RunAsync(async () => (await catalog.CreateAsync(guildId, name, ct)).Status switch
        {
            "Created" => CreatePlaylistResult.Created,
            "AlreadyExists" => CreatePlaylistResult.PlaylistAlreadyExists,
            "InvalidName" => CreatePlaylistResult.InvalidPlaylistName,
            "LimitReached" => CreatePlaylistResult.PlaylistLimitReached,
            _ => CreatePlaylistResult.UnknownError
        }, CreatePlaylistResult.UnknownError, ct);

    public Task<DeletePlaylistResult> DeletePlaylistAsync(ulong guildId, string name, CancellationToken ct) =>
        RunAsync(async () => (await catalog.DeleteAsync(guildId, name, ct)) switch
        {
            "Updated" => DeletePlaylistResult.Deleted,
            "NotFound" => DeletePlaylistResult.DoesNotExist,
            "InvalidName" => DeletePlaylistResult.InvalidPlaylistName,
            _ => DeletePlaylistResult.UnknownError
        }, DeletePlaylistResult.UnknownError, ct);

    public Task<RenamePlaylistResult> RenamePlaylistAsync(ulong guildId, string name, string newName, CancellationToken ct) =>
        RunAsync(async () => (await catalog.RenameAsync(guildId, name, newName, ct)) switch
        {
            "Updated" => RenamePlaylistResult.Renamed,
            "AlreadyExists" => RenamePlaylistResult.PlaylistAlreadyExists,
            "InvalidName" => RenamePlaylistResult.InvalidPlaylistName,
            "NotFound" => RenamePlaylistResult.PlaylistDoesNotExist,
            _ => RenamePlaylistResult.UnknownError
        }, RenamePlaylistResult.UnknownError, ct);

    public Task<RemoveSongResult> RemoveSongFromPlaylistAsync(ulong guildId, string name, int trackNumber, CancellationToken ct) =>
        RunAsync(async () => Map(await catalog.RemoveAsync(guildId, name, trackNumber, ct), RemoveSongResult.UnknownError),
            RemoveSongResult.UnknownError, ct);

    public Task<AddSongResult> AddSongToPlaylistAsync(ulong guildId, string name, string songUrl, CancellationToken ct) =>
        RunAsync(async () =>
        {
            if (!PlaylistSource.IsValid(songUrl))
            {
                return AddSongResult.InvalidSongUrl;
            }
            if (!PlaylistName.TryNormalize(name, out var normalized))
            {
                return AddSongResult.InvalidPlaylistName;
            }
            var target = await catalog.FindAsync(guildId, normalized, ct);
            return target is null ? AddSongResult.PlaylistDoesNotExist
                : await AppendAsync(guildId, target.Id, target.Name, songUrl, null, ct);
        }, AddSongResult.UnknownError, ct);

    public Task<AddSongResult> AddTrackAsync(ulong guildId, long playlistId, string source, string commandId, CancellationToken ct) =>
        RunAsync(() => AppendAsync(guildId, playlistId, null, source, commandId, ct), AddSongResult.UnknownError, ct);

    private async Task<AddSongResult> AppendAsync(ulong guildId, long id, string? name, string source, string? commandId, CancellationToken ct)
    {
        if (!PlaylistSource.IsValid(source))
        {
            return AddSongResult.InvalidSongUrl;
        }
        var existing = await catalog.CheckAppendAsync(guildId, id, name, commandId, ct);
        if (existing is not null)
        {
            return Map(existing.Status, AddSongResult.UnknownError);
        }
        var tracks = await trackProvider.LoadAsync(source.Trim(), true, ct);
        if (tracks is null || tracks.Count == 0)
        {
            return tracks is null ? AddSongResult.InvalidSongUrl : AddSongResult.NoTracksFound;
        }
        var reply = await catalog.AppendAsync(guildId, id, new AppendRequest(commandId, name, tracks[0]), ct);
        return Map(reply.Status, AddSongResult.UnknownError);
    }

    public Task<(ImportPlaylistResult Status, int SavedCount)> ImportPlaylistWithCountAsync(
        ulong guildId, string name, string url, CancellationToken ct) => ImportAsync(guildId, name, url, null, ct);

    public Task<ImportPlaylistResult> ImportPlaylistAsync(ulong guildId, string name, string url, CancellationToken ct) =>
        ImportPlaylistAsync(guildId, name, url, ct, null);

    public async Task<ImportPlaylistResult> ImportPlaylistAsync(ulong guildId, string name, string source, CancellationToken ct, string? commandId) =>
        (await ImportAsync(guildId, name, source, commandId, ct)).Status;

    private Task<(ImportPlaylistResult Status, int SavedCount)> ImportAsync(
        ulong guildId, string name, string source, string? commandId, CancellationToken ct) =>
        RunAsync(async () =>
        {
            if (!PlaylistName.TryNormalize(name, out var normalized))
            {
                return (ImportPlaylistResult.InvalidPlaylistName, 0);
            }
            if (!PlaylistSource.IsValid(source))
            {
                return (ImportPlaylistResult.UnknownError, 0);
            }
            var reply = await catalog.CheckImportAsync(guildId, normalized, commandId, ct);
            if (reply is null)
            {
                var tracks = await trackProvider.LoadAsync(source.Trim(), false, ct);
                if (tracks is null || tracks.Count == 0)
                {
                    return (ImportPlaylistResult.NoTracksFound, 0);
                }
                reply = await catalog.ImportAsync(guildId, new ImportRequest(commandId, normalized, tracks.ToArray()), ct);
            }
            return (Map(reply.Status, ImportPlaylistResult.UnknownError), reply.SavedCount);
        }, (ImportPlaylistResult.UnknownError, 0), ct);

    private static T Map<T>(string status, T fallback) where T : struct, Enum =>
        Enum.TryParse<T>(status, out var value) && value.ToString() == status && Enum.IsDefined(value) ? value : fallback;

    private async Task<T> RunAsync<T>(Func<Task<T>> operation, T failure, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        try
        {
            return await operation();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception error)
        {
            logger.LogError(error, "Playlist owner operation failed.");
            return failure;
        }
    }
}
