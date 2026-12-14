using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Commands;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;
using MelodiasMario.Playback.Host.Hosting.Logging;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.PlaylistServiceInterface;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.PlaylistServiceInterface.Models;
using MelodiasMario.Playback.Infrastructure.Clients.Playlists;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Host.Discord.Features.Playlists.Commands;

/// <summary>
/// Handles the delete playlist text command through validation, service, and localized response boundaries.
/// </summary>
/// <param name="logger">The structured logger used at this operation boundary.</param>
/// <param name="userValidation">The user validation service dependency used by this boundary.</param>
/// <param name="responseBuilder">The response builder dependency used by this boundary.</param>
/// <param name="localizationService">The localization service dependency used by this boundary.</param>
/// <param name="playlistService">The playlist service dependency used by this boundary.</param>
/// <param name="commandHelper">The command helper dependency used by this boundary.</param>
public class DeletePlaylistCommand(
    ILogger<DeletePlaylistCommand> logger,
    IUserValidationService userValidation,
    IResponseBuilder responseBuilder,
    ILocalizationService localizationService,
    IPlaylistService playlistService,
    ICommandHelper commandHelper) : ICommand
{

    /// <inheritdoc />
    public string Name => CommandNames.DeletePlaylist;

    /// <inheritdoc />
    public string Description => localizationService.Get(DescriptionKey);

    /// <inheritdoc />
    public string DescriptionKey => LocalizationKeys.DeletePlaylistCommandDescription;

    /// <summary>
    /// Validates the message context, performs this command&apos;s action, and sends its localized outcome.
    /// </summary>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <returns>A task representing completion of this operation.</returns>
    public async Task ExecuteAsync(IDiscordMessage message)
    {
        logger.CommandInvoked(Name);
        var validationResult = await commandHelper.TryValidateUserAsync(userValidation, responseBuilder, message, default);

        if (validationResult is null)
        {
            return;
        }

        var playlistName = await commandHelper.TryGetArgumentAsync(message, responseBuilder, logger, Name, default);

        if (playlistName is null)
        {
            return;
        }

        var guildId = message.Channel.Guild.Id;
        var safePlaylistName = DiscordTextSanitizer.EscapeMentions(playlistName.Trim());
        using var delegation = PlaylistDelegation.Discord(message.Author?.Id ?? 0, guildId);
        var result = await playlistService.DeletePlaylistAsync(guildId, playlistName, default);
        switch (result)
        {
            case DeletePlaylistResult.Deleted:
                logger.LogInformation("Playlist '{PlaylistName}' deleted successfully in guild {GuildId}.", playlistName, guildId);
                await responseBuilder.SendSuccessAsync(message, LocalizationKeys.DeletePlaylistCommandDeleted, safePlaylistName);
                break;
            case DeletePlaylistResult.DoesNotExist:
                logger.LogWarning("Attempted to delete non-existent playlist '{PlaylistName}' in guild {GuildId}.", playlistName, guildId);
                await responseBuilder.SendWarningAsync(message, LocalizationKeys.DeletePlaylistCommandDoesNotExist, safePlaylistName);
                break;
            case DeletePlaylistResult.InvalidPlaylistName:
                await responseBuilder.SendWarningAsync(message, LocalizationKeys.DeletePlaylistCommandInvalidPlaylistName, safePlaylistName);
                break;
            case DeletePlaylistResult.UnknownError:
                logger.LogError("An unknown error occurred while attempting to delete playlist '{PlaylistName}' in guild {GuildId}.", playlistName, guildId);
                await responseBuilder.SendErrorAsync(message, LocalizationKeys.DeletePlaylistCommandUnknownError, safePlaylistName);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(result), result, null);
        }

        logger.CommandExecuted(Name);
    }
}
