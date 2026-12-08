using DC_bot.Interface.Service.Music.PlaylistServiceInterface.Models;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Core.Playlists.UseCases;
using Microsoft.Extensions.Logging;

namespace DC_bot.Service.Music.PlaylistService;

/// <summary>
/// Creates, deletes, and renames guild playlists while enforcing naming and ownership rules.
/// </summary>
/// <param name="renamePlaylistUseCase">Renames the resolved guild playlist.</param>
/// <param name="deletePlaylistUseCase">Deletes the resolved guild playlist.</param>
/// <param name="createPlaylistUseCase">Creates playlists through the common owner workflow.</param>
/// <param name="logger">The structured logger used at this operation boundary.</param>
internal sealed class PlaylistMutationService(
    RenamePlaylistUseCase renamePlaylistUseCase,
    DeletePlaylistUseCase deletePlaylistUseCase,
    CreatePlaylistUseCase createPlaylistUseCase,
    ILogger<PlaylistService> logger)
{

    /// <summary>
    /// Deletes a guild-owned playlist after validating and normalizing its name.
    /// </summary>
    /// <param name="guildId">The Discord guild whose state or operation is addressed.</param>
    /// <param name="playlistName">The playlist name supplied for this operation.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>The asynchronous operation result, including its status or value when completed.</returns>
    internal async Task<DeletePlaylistResult> DeletePlaylistAsync(
        ulong guildId,
        string playlistName,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var status = await deletePlaylistUseCase.ExecuteAsync(new PlaylistReference<PlaylistMutationTarget>.ByName(guildId, playlistName), cancellationToken);

            return status switch
            {
                PlaylistMutationStatus.Updated => DeletePlaylistResult.Deleted,
                PlaylistMutationStatus.InvalidName => DeletePlaylistResult.InvalidPlaylistName,
                PlaylistMutationStatus.NotFound => DeletePlaylistResult.DoesNotExist,
                _ => DeletePlaylistResult.UnknownError
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to delete playlist {PlaylistName} for guild {GuildId}", playlistName, guildId);
            return DeletePlaylistResult.UnknownError;
        }
    }

    /// <summary>
    /// Renames a guild-owned playlist after validating names and checking for conflicts.
    /// </summary>
    /// <param name="guildId">The Discord guild whose state or operation is addressed.</param>
    /// <param name="currentName">The current name supplied for this operation.</param>
    /// <param name="newName">The new name supplied for this operation.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>The asynchronous operation result, including its status or value when completed.</returns>
    internal async Task<RenamePlaylistResult> RenamePlaylistAsync(
        ulong guildId,
        string currentName,
        string newName,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var status = await renamePlaylistUseCase.ExecuteAsync(new PlaylistReference<PlaylistMutationTarget>.ByName(guildId, currentName), newName, cancellationToken);

            return status switch
            {
                PlaylistMutationStatus.Updated => RenamePlaylistResult.Renamed,
                PlaylistMutationStatus.InvalidName => RenamePlaylistResult.InvalidPlaylistName,
                PlaylistMutationStatus.NotFound => RenamePlaylistResult.PlaylistDoesNotExist,
                PlaylistMutationStatus.AlreadyExists => RenamePlaylistResult.PlaylistAlreadyExists,
                _ => RenamePlaylistResult.UnknownError
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to rename playlist {CurrentName} to {NewName} for guild {GuildId}", currentName, newName, guildId);
            return RenamePlaylistResult.UnknownError;
        }
    }

    /// <summary>
    /// Creates a named empty playlist when its name and the guild&apos;s playlist limit permit it.
    /// </summary>
    /// <param name="guildId">The Discord guild whose state or operation is addressed.</param>
    /// <param name="playlistName">The playlist name supplied for this operation.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>The asynchronous operation result, including its status or value when completed.</returns>
    internal async Task<CreatePlaylistResult> CreatePlaylistAsync(
        ulong guildId,
        string playlistName,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var result = await createPlaylistUseCase.ExecuteAsync(guildId, playlistName, cancellationToken);

            switch (result.Status)
            {
                case PlaylistCreationStatus.Created:
                    logger.LogInformation("Created new playlist {PlaylistName} for guild {GuildId}", result.PlaylistName, guildId);
                    return CreatePlaylistResult.Created;
                case PlaylistCreationStatus.InvalidName:
                    return CreatePlaylistResult.InvalidPlaylistName;
                case PlaylistCreationStatus.AlreadyExists:
                    logger.LogWarning("Playlist {PlaylistName} already exists for guild {GuildId}", result.PlaylistName, guildId);
                    return CreatePlaylistResult.PlaylistAlreadyExists;
                case PlaylistCreationStatus.LimitReached:
                    logger.LogWarning("Playlist limit reached for guild {GuildId}", guildId);
                    return CreatePlaylistResult.PlaylistLimitReached;
                default:
                    throw new ArgumentOutOfRangeException(nameof(result.Status));
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to create playlist {PlaylistName} for guild {GuildId}", playlistName, guildId);
            return CreatePlaylistResult.UnknownError;
        }
    }
}
