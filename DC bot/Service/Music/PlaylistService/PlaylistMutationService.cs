using DC_bot.Interface.Service.Music.PlaylistServiceInterface.Models;
using DC_bot.Interface.Service.Persistence.Exceptions;
using DC_bot.Interface.Service.Persistence.Playlists;
using DC_bot.Validation;
using MelodiasMario.Playlists.Core.Playlists.Models;
using MelodiasMario.Playlists.Core.Playlists.UseCases;
using Microsoft.Extensions.Logging;

namespace DC_bot.Service.Music.PlaylistService;

/// <summary>
/// Creates, deletes, and renames guild playlists while enforcing naming and ownership rules.
/// </summary>
/// <param name="playlistRepository">The playlist repository dependency used by this boundary.</param>
/// <param name="createPlaylistUseCase">Creates playlists through the common owner workflow.</param>
/// <param name="logger">The structured logger used at this operation boundary.</param>
internal sealed class PlaylistMutationService(
    IPlaylistRepository playlistRepository,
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
        cancellationToken.ThrowIfCancellationRequested();

        if (!PlaylistNameValidator.TryNormalize(playlistName, out playlistName))
        {
            return DeletePlaylistResult.InvalidPlaylistName;
        }

        try
        {
            var playlist = await playlistRepository.GetByGuildAndNameAsync(guildId, playlistName, cancellationToken: cancellationToken);

            if (playlist is null)
            {
                logger.LogInformation("Playlist {PlaylistName} was not found for guild {GuildId}", playlistName, guildId);
                return DeletePlaylistResult.DoesNotExist;
            }

            var deleted = await playlistRepository.DeleteByGuildAndNameAsync(guildId, playlistName, cancellationToken: cancellationToken);
            return deleted ? DeletePlaylistResult.Deleted : DeletePlaylistResult.UnknownError;
        }
        catch (OperationCanceledException)when (cancellationToken.IsCancellationRequested)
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
        cancellationToken.ThrowIfCancellationRequested();

        if (!PlaylistNameValidator.TryNormalize(currentName, out currentName)
            || !PlaylistNameValidator.TryNormalize(newName, out newName))
        {
            return RenamePlaylistResult.InvalidPlaylistName;
        }

        try
        {
            var playlist = await playlistRepository.GetByGuildAndNameAsync(guildId, currentName, cancellationToken: cancellationToken);

            if (playlist is null)
            {
                logger.LogInformation("Playlist {PlaylistName} was not found for guild {GuildId}", currentName, guildId);
                return RenamePlaylistResult.PlaylistDoesNotExist;
            }

            var newNameExists = await playlistRepository.ExistsAsync(guildId, newName, cancellationToken: cancellationToken);

            if (newNameExists)
            {
                logger.LogWarning("Playlist {PlaylistName} already exists for guild {GuildId}", newName, guildId);
                return RenamePlaylistResult.PlaylistAlreadyExists;
            }

            var renamed = await playlistRepository.RenameAsync(guildId, currentName, newName, cancellationToken: cancellationToken);

            if (!renamed)
            {
                return RenamePlaylistResult.UnknownError;
            }

            logger.LogInformation("Renamed playlist {CurrentName} to {NewName} for guild {GuildId}", currentName, newName, guildId);
            return RenamePlaylistResult.Renamed;
        }
        catch (UniqueConstraintConflictException ex)
        {
            logger.LogWarning(ex, "Playlist {PlaylistName} already exists for guild {GuildId}", newName, guildId);
            return RenamePlaylistResult.PlaylistAlreadyExists;
        }
        catch (OperationCanceledException)when (cancellationToken.IsCancellationRequested)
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
