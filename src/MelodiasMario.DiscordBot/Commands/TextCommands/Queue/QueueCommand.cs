using MelodiasMario.Constants;
using MelodiasMario.Interface;
using MelodiasMario.Interface.Core;
using MelodiasMario.Interface.Discord;
using MelodiasMario.Interface.Service.Localization;
using MelodiasMario.Interface.Service.Music.Playback;
using MelodiasMario.Interface.Service.Music.Queue;
using MelodiasMario.Interface.Service.Presentation;
using MelodiasMario.Logging;
using MelodiasMario.Service.Presentation;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Commands.TextCommands.Queue;

/// <summary>
/// Handles the view queue text command through validation, service, and localized response boundaries.
/// </summary>
/// <param name="musicQueueService">The music queue service dependency used by this boundary.</param>
/// <param name="userValidation">The user validation service dependency used by this boundary.</param>
/// <param name="logger">The structured logger used at this operation boundary.</param>
/// <param name="responseBuilder">The response builder dependency used by this boundary.</param>
/// <param name="localizationService">The localization service dependency used by this boundary.</param>
/// <param name="commandHelper">The command helper dependency used by this boundary.</param>
/// <param name="currentTrack">Reads the persisted current track for the queue heading.</param>
/// <param name="pagination">Owns caller-bound navigation for long read-only results.</param>
public class QueueCommand(
    IMusicQueueService musicQueueService,
    IUserValidationService userValidation,
    ILogger<QueueCommand> logger,
    IResponseBuilder responseBuilder,
    ILocalizationService localizationService,
    ICommandHelper commandHelper,
    DiscordPaginationService pagination,
    ICurrentTrackService currentTrack) : ICommand
{

    /// <inheritdoc />
    public string Name => CommandNames.Queue;

    /// <inheritdoc />
    public string Description => localizationService.Get(DescriptionKey);

    /// <inheritdoc />
    public string DescriptionKey => LocalizationKeys.QueueCommandDescription;

    /// <summary>
    /// Validates the message context, performs this command&apos;s action, and sends its localized outcome.
    /// </summary>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <returns>A task representing completion of this operation.</returns>
    public async Task ExecuteAsync(IDiscordMessage message)
    {
        if ((message.Content ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length > 1)
        {
            await responseBuilder.SendUsageAsync(message, Name);
            return;
        }

        logger.CommandInvoked(Name);
        var validationResult = await commandHelper.TryValidateUserAsync(userValidation, responseBuilder, message, default);

        if (validationResult is null)
        {
            return;
        }

        var guildId = message.Channel.Guild.Id;
        var queue = await musicQueueService.ViewQueue(guildId, default);

        var current = await currentTrack.GetCurrentTrackAsync(guildId);

        if (queue.Count == 0 && current is null)
        {
            await responseBuilder.SendWarningAsync(message, LocalizationKeys.QueueCommandEmpty);
            logger.QueueIsEmpty();
            return;
        }

        await pagination.SendAsync(message, responseBuilder.BuildQueuePages(guildId, queue, current));
        logger.CommandExecuted(Name);
    }
}
