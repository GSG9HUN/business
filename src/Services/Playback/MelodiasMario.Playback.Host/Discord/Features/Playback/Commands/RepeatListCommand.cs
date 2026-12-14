using MelodiasMario.Playback.Core.Playback.Models;
using MelodiasMario.Playback.Core.Playback.UseCases;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Commands;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;
using MelodiasMario.Playback.Host.Discord.Features.Playback.Presentation;
using MelodiasMario.Playback.Host.Hosting.Logging;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Queue;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Host.Discord.Features.Playback.Commands;

/// <summary>
/// Handles the repeat list text command through validation, service, and localized response boundaries.
/// </summary>
/// <param name="toggleListRepeatUseCase">Toggles list repeat atomically.</param>
/// <param name="queueService">The music queue service dependency used by this boundary.</param>
/// <param name="userValidation">The user validation service dependency used by this boundary.</param>
/// <param name="logger">The structured logger used at this operation boundary.</param>
/// <param name="responseBuilder">The response builder dependency used by this boundary.</param>
/// <param name="trackFormatterService">The track formatter service dependency used by this boundary.</param>
/// <param name="localizationService">The localization service dependency used by this boundary.</param>
/// <param name="commandHelper">The command helper dependency used by this boundary.</param>
public class RepeatListCommand(
    ToggleListRepeatUseCase toggleListRepeatUseCase,
    IMusicQueueService queueService,
    IUserValidationService userValidation,
    ILogger<RepeatListCommand> logger,
    IResponseBuilder responseBuilder,
    ITrackFormatterService trackFormatterService,
    ILocalizationService localizationService,
    ICommandHelper commandHelper) : ICommand
{

    /// <inheritdoc />
    public string Name => CommandNames.RepeatList;

    /// <inheritdoc />
    public string Description => localizationService.Get(DescriptionKey);

    /// <inheritdoc />
    public string DescriptionKey => LocalizationKeys.RepeatListCommandDescription;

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

        var result = await toggleListRepeatUseCase.ExecuteAsync(guildId, default);
        if (result == RepeatChangeResult.Conflict)
        {
            await responseBuilder.SendWarningAsync(message, LocalizationKeys.RepeatListCommandTrackAlreadyRepeating);
            logger.CommandExecuted(Name);
            return;
        }

        if (result == RepeatChangeResult.Disabled)
        {
            await responseBuilder.SendSuccessAsync(message, LocalizationKeys.RepeatListCommandRepeatingOff, await trackFormatterService.FormatCurrentTrackListAsync(guildId, default));
            logger.CommandExecuted(Name);
            return;
        }

        if (result == RepeatChangeResult.Empty)
        {
            await responseBuilder.SendWarningAsync(message, LocalizationKeys.QueueCommandEmpty);
            return;
        }

        var batch = await queueService.GetRepeatableQueue(guildId, default);
        await responseBuilder.SendSuccessAsync(message, LocalizationKeys.RepeatListCommandRepeatingOn, string.Join("\n", batch.Take(10)
            .Select(track => $"{track.Author} - {track.Title}")));
        logger.CommandExecuted(Name);
    }
}
