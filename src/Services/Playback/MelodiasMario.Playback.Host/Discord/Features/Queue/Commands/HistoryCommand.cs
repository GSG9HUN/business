using DC_bot.Constants;
using DC_bot.Interface;
using DC_bot.Interface.Discord;
using DC_bot.Interface.Service.Localization;
using DC_bot.Interface.Service.Presentation;
using DC_bot.Service.Presentation;
using MelodiasMario.Playback.Core.Queue.UseCases;

namespace DC_bot.Commands.TextCommands.Queue;

/// <summary>
/// Handles the history text command through validation, service, and localized response boundaries.
/// </summary>
/// <param name="getQueueHistoryUseCase">Reads the guild's recent batches.</param>
/// <param name="pagination">Owns caller-bound history navigation.</param>
/// <param name="localizationService">The localization service dependency used by this boundary.</param>
/// <param name="responseBuilder">The response builder dependency used by this boundary.</param>
public sealed class HistoryCommand(
    GetQueueHistoryUseCase getQueueHistoryUseCase,
    DiscordPaginationService pagination,
    ILocalizationService localizationService,
    IResponseBuilder responseBuilder) : ICommand
{

    /// <inheritdoc />
    public string Name => CommandNames.History;

    /// <inheritdoc />
    public string Description => localizationService.Get(DescriptionKey);

    /// <inheritdoc />
    public string DescriptionKey => LocalizationKeys.HistoryCommandDescription;

    /// <summary>
    /// Lists the guild&apos;s recent playback batches without requiring voice membership or changing playback state.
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

        var guildId = message.Channel.Guild?.Id ?? 0;

        if (guildId == 0)
        {
            await responseBuilder.SendWarningAsync(message, LocalizationKeys.SlashCommandGuildOnly);
            return;
        }

        var batches = await getQueueHistoryUseCase.ExecuteAsync(guildId, default);

        if (batches.Count == 0)
        {
            await responseBuilder.SendInfoAsync(message, LocalizationKeys.HistoryCommandEmpty);
            return;
        }

        if (batches.Count <= 10)
        {
            await responseBuilder.SendHistoryAsync(message, batches);
            return;
        }

        await pagination.SendAsync(message, responseBuilder.BuildHistoryPages(guildId, batches));
    }
}
