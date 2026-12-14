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
/// Handles the remove song from playlist text command through validation, service, and localized response boundaries.
/// </summary>
/// <param name="logger">The structured logger used at this operation boundary.</param>
/// <param name="userValidation">The user validation service dependency used by this boundary.</param>
/// <param name="responseBuilder">The response builder dependency used by this boundary.</param>
/// <param name="localizationService">The localization service dependency used by this boundary.</param>
/// <param name="playlistService">The playlist service dependency used by this boundary.</param>
/// <param name="commandHelper">The command helper dependency used by this boundary.</param>
public class RemoveSongFromPlaylistCommand(
    ILogger<RemoveSongFromPlaylistCommand> logger,
    IUserValidationService userValidation,
    IResponseBuilder responseBuilder,
    ILocalizationService localizationService,
    IPlaylistService playlistService,
    ICommandHelper commandHelper) : ICommand
{

    /// <inheritdoc />
    public string Name => CommandNames.RemoveSongFromPlaylist;

    /// <inheritdoc />
    public string Description => localizationService.Get(DescriptionKey);

    /// <inheritdoc />
    public string DescriptionKey => LocalizationKeys.RemoveSongFromPlaylistCommandDescription;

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

        var parsed = await commandHelper.TryParsePlaylistArgumentsAsync(message, responseBuilder, logger, Name, default);

        if (parsed is null)
        {
            return;
        }

        var (playlistName, trackNumberText) = parsed.Value;
        var safePlaylistName = DiscordTextSanitizer.EscapeMentions(playlistName.Trim());
        var guildId = message.Channel.Guild.Id;

        if (!int.TryParse(trackNumberText, out var trackNumber)
            || trackNumber <= 0)
        {
            await responseBuilder.SendWarningAsync(message, LocalizationKeys.RemoveSongFromPlaylistCommandInvalidTrackNumber, safePlaylistName, trackNumberText);
            return;
        }

        using var delegation = PlaylistDelegation.Discord(message.Author?.Id ?? 0, guildId);
        var result = await playlistService.RemoveSongFromPlaylistAsync(guildId, playlistName, trackNumber, default);
        switch (result)
        {
            case RemoveSongResult.Removed:
                await responseBuilder.SendSuccessAsync(message, LocalizationKeys.RemoveSongFromPlaylistCommandRemoved, safePlaylistName, trackNumber);
                break;
            case RemoveSongResult.PlaylistDoesNotExist:
                await responseBuilder.SendWarningAsync(message, LocalizationKeys.RemoveSongFromPlaylistCommandPlaylistDoesNotExist, safePlaylistName);
                break;
            case RemoveSongResult.SongNotFound:
                await responseBuilder.SendWarningAsync(message, LocalizationKeys.RemoveSongFromPlaylistCommandSongNotFound, safePlaylistName, trackNumber);
                break;
            case RemoveSongResult.InvalidPlaylistName:
                await responseBuilder.SendWarningAsync(message, LocalizationKeys.RemoveSongFromPlaylistCommandInvalidPlaylistName, safePlaylistName);
                break;
            case RemoveSongResult.InvalidTrackNumber:
                await responseBuilder.SendWarningAsync(message, LocalizationKeys.RemoveSongFromPlaylistCommandInvalidTrackNumber, safePlaylistName, trackNumber);
                break;
            case RemoveSongResult.UnknownError:
                await responseBuilder.SendErrorAsync(message, LocalizationKeys.RemoveSongFromPlaylistCommandUnknownError, safePlaylistName, trackNumber);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(result), result, null);
        }

        logger.CommandExecuted(Name);
    }
}
