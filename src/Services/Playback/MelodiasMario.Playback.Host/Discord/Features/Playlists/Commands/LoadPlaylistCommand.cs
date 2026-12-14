using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Commands;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;
using MelodiasMario.Playback.Host.Hosting.Logging;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.PlaylistServiceInterface;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.PlaylistServiceInterface.Models;
using MelodiasMario.Playback.Host.Runtime.Music.PlaylistService;
using MelodiasMario.Playback.Infrastructure.Clients.Playlists;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Host.Discord.Features.Playlists.Commands;

/// <summary>
/// Handles the load playlist text command through validation, service, and localized response boundaries.
/// </summary>
/// <param name="logger">The structured logger used at this operation boundary.</param>
/// <param name="userValidation">The user validation service dependency used by this boundary.</param>
/// <param name="responseBuilder">The response builder dependency used by this boundary.</param>
/// <param name="localizationService">The localization service dependency used by this boundary.</param>
/// <param name="playlistService">The playlist service dependency used by this boundary.</param>
/// <param name="playlistPlaybackService">Queues the snapshot under the current session.</param>
/// <param name="commandHelper">The command helper dependency used by this boundary.</param>
public class LoadPlaylistCommand(
    ILogger<LoadPlaylistCommand> logger,
    IUserValidationService userValidation,
    IResponseBuilder responseBuilder,
    ILocalizationService localizationService,
    IPlaylistService playlistService,
    PlaylistPlaybackService playlistPlaybackService,
    ICommandHelper commandHelper) : ICommand
{

    /// <inheritdoc />
    public string Name => CommandNames.LoadPlaylist;

    /// <inheritdoc />
    public string Description => localizationService.Get(DescriptionKey);

    /// <inheritdoc />
    public string DescriptionKey => LocalizationKeys.LoadPlaylistCommandDescription;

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

        var playlistName = await commandHelper.TryGetArgumentAsync(message, responseBuilder, logger, Name);

        if (playlistName is null)
        {
            return;
        }

        var guildId = message.Channel.Guild.Id;
        using var delegation = PlaylistDelegation.Discord(message.Author.Id, guildId);
        var result = await playlistService.LoadPlaylistAsync(guildId, message.Author.Id, playlistName, default);
        var safePlaylistName = DiscordTextSanitizer.EscapeMentions((result.Playlist?.Name ?? playlistName).Trim());
        switch (result.Status)
        {
            case LoadPlaylistStatus.Loaded:

                if (result.Playlist is null || result.Playlist.Tracks.Count == 0)
                {
                    await responseBuilder.SendWarningAsync(message, LocalizationKeys.LoadPlaylistCommandEmptyPlaylist, safePlaylistName);
                    break;
                }

                var tracks = result.Playlist.Tracks;
                var outcome = await playlistPlaybackService.EnqueueAsync(
                    guildId, message, validationResult.Member?.VoiceState?.Channel,
                    tracks.Select(track => track.TrackIdentifier), PlaybackStartReason.JoinQueue,
                    async () => await responseBuilder.SendSuccessAsync(message,
                        LocalizationKeys.LoadPlaylistCommandLoaded, safePlaylistName, tracks.Count), default);

                if (outcome.Error == "VoiceConnectionFailed")
                {
                    return;
                }

                if (outcome.Error == "PlaybackSuperseded")
                {
                    await responseBuilder.SendValidationErrorAsync(message, ValidationErrorKeys.PlaybackSuperseded, default);
                    return;
                }

                if (outcome.Error is not null)
                {
                    await responseBuilder.SendErrorAsync(message, LocalizationKeys.LoadPlaylistCommandUnknownError, safePlaylistName);
                }
                else if (outcome.Start is not null)
                {
                    await HandlePlaybackStartResultAsync(message, outcome.Start);
                }

                break;
            case LoadPlaylistStatus.NotFound:
                await responseBuilder.SendWarningAsync(message, LocalizationKeys.LoadPlaylistCommandNotFound, safePlaylistName);
                break;
            case LoadPlaylistStatus.EmptyPlaylist:
                await responseBuilder.SendWarningAsync(message, LocalizationKeys.LoadPlaylistCommandEmptyPlaylist, safePlaylistName);
                break;
            case LoadPlaylistStatus.UnknownError:
                await responseBuilder.SendErrorAsync(message, LocalizationKeys.LoadPlaylistCommandUnknownError, safePlaylistName);
                break;
            case LoadPlaylistStatus.InvalidPlaylistName:
                await responseBuilder.SendWarningAsync(message, LocalizationKeys.LoadPlaylistCommandInvalidPlaylistName, safePlaylistName);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(result), result.Status, null);
        }

        logger.CommandExecuted(Name);
    }

    /// <summary>
    /// Translates playback-start status into a structured mobile-command result.
    /// </summary>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="startResult">The start result supplied for this operation.</param>
    /// <returns>A task representing completion of this operation.</returns>
    private async Task HandlePlaybackStartResultAsync(IDiscordMessage message, PlaybackStartResult startResult)
    {
        logger.LogDebug("LoadPlaylist auto-start result: {Status}, operationId: {OperationId}, queueItemId: {QueueItemId}", startResult.Status, startResult.OperationId, startResult.QueueItemId);
        switch (startResult.Status)
        {
            case PlaybackStartStatus.Started:
            case PlaybackStartStatus.Queued:
                return;
            case PlaybackStartStatus.StartedStatePending:
                await responseBuilder.SendValidationErrorAsync(message, ValidationErrorKeys.PlaybackStatePending, default);
                return;
            case PlaybackStartStatus.Unknown:
                await responseBuilder.SendValidationErrorAsync(message, ValidationErrorKeys.PlaybackOutcomeUnknown, default);
                return;
            case PlaybackStartStatus.Superseded:
                await responseBuilder.SendValidationErrorAsync(message, ValidationErrorKeys.PlaybackSuperseded, default);
                return;
            case PlaybackStartStatus.Busy:
                await responseBuilder.SendValidationErrorAsync(message, ValidationErrorKeys.PlaybackBusy, default);
                return;
            case PlaybackStartStatus.Empty:
            case PlaybackStartStatus.NotStarted:
                await responseBuilder.SendValidationErrorAsync(message, ValidationErrorKeys.LavalinkError, default);
                return;
            default:
                throw new ArgumentOutOfRangeException(nameof(startResult), startResult.Status, null);
        }
    }

    /// <summary>
    /// Appends requested tracks only while the captured session still owns the guild.
    /// </summary>
    /// <param name="session">The captured player generation whose ownership must remain current.</param>
    /// <param name="guildId">The Discord guild whose state or operation is addressed.</param>
    /// <param name="tracks">The tracks supplied for this operation.</param>
    /// <returns>A task yielding whether the requested check or operation succeeded.</returns>
}
