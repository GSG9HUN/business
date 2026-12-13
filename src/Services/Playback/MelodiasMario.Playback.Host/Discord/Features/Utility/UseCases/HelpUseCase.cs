using DC_bot.Constants;
using DC_bot.Interface.Core;
using DC_bot.Interface.Discord;
using DC_bot.Interface.Service.Presentation;
using DC_bot.Service.Presentation;

namespace MelodiasMario.Playback.Host.Discord.Features.Utility.UseCases;

public sealed class HelpUseCase(
    IUserValidationService users,
    IResponseBuilder responses,
    IHelpResponseBuilder help,
    DiscordPaginationService pagination)
{
    public async Task ExecuteAsync(IDiscordMessage message, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (users.IsBotUser(message))
        {
            return;
        }

        var guildId = message.Channel.Guild?.Id ?? 0;
        if (guildId == 0)
        {
            await responses.SendWarningAsync(message, LocalizationKeys.SlashCommandGuildOnly, cancellationToken);
            return;
        }

        var words = (message.Content ?? string.Empty).Split((char[]?)null, 3, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length > 2 || (words.Length == 2 && words[1].Length > 64))
        {
            await responses.SendUsageAsync(message, CommandNames.Help, cancellationToken);
            return;
        }

        var name = words.Length == 2 ? words[1] : null;
        var view = help.Create(guildId, name, cancellationToken);
        if (view is null)
        {
            await responses.SendWarningAsync(message, LocalizationKeys.HelpCommandUnknown, cancellationToken, name!);
            return;
        }

        await pagination.SendHelpAsync(message, view, cancellationToken);
    }
}
