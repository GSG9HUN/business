using MelodiasMario.Playback.Core.Queue.UseCases;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Commands;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;
using MelodiasMario.Playback.Host.Discord.Features.Playback.Presentation;
using MelodiasMario.Playback.Host.Hosting.Logging;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Host.Discord.Features.Queue.Commands;

/// <summary>
/// Handles the view queue text command through validation, service, and localized response boundaries.
/// </summary>
/// <param name="getQueueUseCase">Reads the waiting tracks and current heading.</param>
/// <param name="userValidation">The user validation service dependency used by this boundary.</param>
/// <param name="logger">The structured logger used at this operation boundary.</param>
/// <param name="responseBuilder">The response builder dependency used by this boundary.</param>
/// <param name="localizationService">The localization service dependency used by this boundary.</param>
/// <param name="commandHelper">The command helper dependency used by this boundary.</param>
/// <param name="pagination">Owns caller-bound navigation for long read-only results.</param>
public class QueueCommand(
    GetQueueUseCase<ILavaLinkTrack> getQueueUseCase,
    IUserValidationService userValidation,
    ILogger<QueueCommand> logger,
    IResponseBuilder responseBuilder,
    ILocalizationService localizationService,
    ICommandHelper commandHelper,
    DiscordPaginationService pagination) : ICommand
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
        var queue = await getQueueUseCase.ExecuteAsync(guildId, true, default);

        if (queue.IsEmpty)
        {
            await responseBuilder.SendWarningAsync(message, LocalizationKeys.QueueCommandEmpty);
            logger.QueueIsEmpty();
            return;
        }

        await pagination.SendAsync(message, responseBuilder.BuildQueuePages(guildId, queue.Waiting, queue.Current));
        logger.CommandExecuted(Name);
    }
}
