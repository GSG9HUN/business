using DC_bot.Constants;
using DC_bot.Interface;
using DC_bot.Interface.Discord;
using DC_bot.Interface.Service.Localization;
using MelodiasMario.Playback.Host.Discord.Features.Utility.UseCases;

namespace DC_bot.Commands.TextCommands.Utility;

public sealed class PingCommand(PingUseCase useCase, ILocalizationService localization) : ICancellableCommand
{
    public string Name => CommandNames.Ping;
    public string Description => localization.Get(DescriptionKey);
    public string DescriptionKey => LocalizationKeys.PingCommandDescription;

    public Task ExecuteAsync(IDiscordMessage message) => ExecuteAsync(message, CancellationToken.None);

    public Task ExecuteAsync(IDiscordMessage message, CancellationToken cancellationToken) =>
        useCase.ExecuteAsync(message, cancellationToken);
}
