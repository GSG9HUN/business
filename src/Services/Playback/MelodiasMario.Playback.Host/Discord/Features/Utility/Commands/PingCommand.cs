using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Commands;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Features.Utility.UseCases;

namespace MelodiasMario.Playback.Host.Discord.Features.Utility.Commands;

public sealed class PingCommand(PingUseCase useCase, ILocalizationService localization) : ICancellableCommand
{
    public string Name => CommandNames.Ping;
    public string Description => localization.Get(DescriptionKey);
    public string DescriptionKey => LocalizationKeys.PingCommandDescription;

    public Task ExecuteAsync(IDiscordMessage message) => ExecuteAsync(message, CancellationToken.None);

    public Task ExecuteAsync(IDiscordMessage message, CancellationToken cancellationToken) =>
        useCase.ExecuteAsync(message, cancellationToken);
}
