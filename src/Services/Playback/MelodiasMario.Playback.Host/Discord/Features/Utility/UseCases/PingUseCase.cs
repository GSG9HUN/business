using DC_bot.Constants;
using DC_bot.Interface.Core;
using DC_bot.Interface.Discord;
using DC_bot.Interface.Service.Presentation;

namespace MelodiasMario.Playback.Host.Discord.Features.Utility.UseCases;

public sealed class PingUseCase(
    IUserValidationService users,
    IResponseBuilder responses)
{
    public async Task ExecuteAsync(IDiscordMessage message, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (users.IsBotUser(message))
        {
            return;
        }

        if ((message.Content ?? string.Empty).Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries).Length > 1)
        {
            await responses.SendUsageAsync(message, CommandNames.Ping, cancellationToken);
            return;
        }

        await responses.SendSuccessAsync(message, LocalizationKeys.PingCommandResponse, cancellationToken);
    }
}
