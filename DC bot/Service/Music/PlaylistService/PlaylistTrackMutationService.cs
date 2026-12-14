using DC_bot.Interface.Service.Music.PlaylistServiceInterface.Models;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Core.Playlists.UseCases;
using Microsoft.Extensions.Logging;

namespace DC_bot.Service.Music.PlaylistService;

/// <summary>Maps shared operations to the existing Discord and durable command result contracts.</summary>
public sealed class PlaylistTrackMutationService(
    AddPlaylistTrackUseCase addPlaylistTrackUseCase,
    ImportPlaylistUseCase importPlaylistUseCase,
    RemovePlaylistTrackUseCase removePlaylistTrackUseCase,
    ILogger<PlaylistService> logger) : IQueuedPlaylistWriter
{
    public Task<AddSongResult> AddTrackAsync(ulong guildId, long playlistId, string source, string commandId, CancellationToken ct) =>
        AddAsync(new PlaylistReference<PlaylistMutationTarget>.Resolved(new PlaylistMutationTarget(guildId, playlistId)), source, commandId, ct);

    public async Task<ImportPlaylistResult> ImportPlaylistAsync(
        ulong guildId, string name, string source, CancellationToken cancellationToken, string? commandId = null)
    {
        return (await ImportPlaylistWithCountAsync(guildId, name, source, cancellationToken, commandId)).Status;
    }

    internal async Task<(ImportPlaylistResult Status, int SavedCount)> ImportPlaylistWithCountAsync(
        ulong guildId, string name, string source, CancellationToken cancellationToken, string? commandId = null)
    {
        var result = await RunAsync(
            () => importPlaylistUseCase.ExecuteAsync(guildId, name, source, commandId, cancellationToken),
            new TrackChange(TrackChangeStatus.UnknownError), cancellationToken);

        var status = result.Status switch
        {
            TrackChangeStatus.Saved => ImportPlaylistResult.Saved,
            TrackChangeStatus.AlreadyExists => ImportPlaylistResult.AlreadyExists,
            TrackChangeStatus.NoTracksFound => ImportPlaylistResult.NoTracksFound,
            TrackChangeStatus.InvalidPlaylistName => ImportPlaylistResult.InvalidPlaylistName,
            TrackChangeStatus.PlaylistLimitReached => ImportPlaylistResult.PlaylistLimitReached,
            TrackChangeStatus.TrackLimitExceeded => ImportPlaylistResult.TrackLimitExceeded,
            _ => ImportPlaylistResult.UnknownError
        };

        return (status, result.SavedCount);
    }

    internal Task<AddSongResult> AddSongToPlaylistAsync(
        ulong guildId, string name, string source, CancellationToken cancellationToken)
    {
        return AddAsync(new PlaylistReference<PlaylistMutationTarget>.ByName(guildId, name), source, null, cancellationToken);
    }

    internal async Task<AddSongResult> AddAsync(
        PlaylistReference<PlaylistMutationTarget> request, string source, string? commandId, CancellationToken cancellationToken)
    {
        var status = await RunAsync(
            () => addPlaylistTrackUseCase.ExecuteAsync(request, source, commandId, cancellationToken),
            TrackChangeStatus.UnknownError, cancellationToken);

        return status switch
        {
            TrackChangeStatus.Added => AddSongResult.Added,
            TrackChangeStatus.PlaylistDoesNotExist => AddSongResult.PlaylistDoesNotExist,
            TrackChangeStatus.NoTracksFound => AddSongResult.NoTracksFound,
            TrackChangeStatus.InvalidSongUrl => AddSongResult.InvalidSongUrl,
            TrackChangeStatus.InvalidPlaylistName => AddSongResult.InvalidPlaylistName,
            TrackChangeStatus.TrackLimitReached => AddSongResult.TrackLimitReached,
            _ => AddSongResult.UnknownError
        };
    }

    internal async Task<RemoveSongResult> RemoveSongFromPlaylistAsync(
        ulong guildId, string name, int trackNumber, CancellationToken cancellationToken)
    {
        var request = new PlaylistReference<PlaylistMutationTarget>.ByName(guildId, name);
        var status = await RunAsync(
            () => removePlaylistTrackUseCase.ExecuteAsync(request, trackNumber, cancellationToken),
            TrackChangeStatus.UnknownError, cancellationToken);

        return status switch
        {
            TrackChangeStatus.Removed => RemoveSongResult.Removed,
            TrackChangeStatus.PlaylistDoesNotExist => RemoveSongResult.PlaylistDoesNotExist,
            TrackChangeStatus.SongNotFound => RemoveSongResult.SongNotFound,
            TrackChangeStatus.InvalidPlaylistName => RemoveSongResult.InvalidPlaylistName,
            TrackChangeStatus.InvalidTrackNumber => RemoveSongResult.InvalidTrackNumber,
            _ => RemoveSongResult.UnknownError
        };
    }

    private async Task<T> RunAsync<T>(Func<Task<T>> operation, T failure, CancellationToken cancellationToken)
    {
        try
        {
            return await operation();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Playlist track operation failed.");
            return failure;
        }
    }
}
