using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Commands;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Features.Utility.UseCases;

namespace MelodiasMario.Playback.Host.Discord.Features.Utility.Commands;

public sealed class TagCommand(TagUseCase useCase, ILocalizationService localization) : ICancellableCommand
{
    public string Name => CommandNames.Tag;
    public string Description => localization.Get(DescriptionKey);
    public string DescriptionKey => LocalizationKeys.TagCommandDescription;

    public Task ExecuteAsync(IDiscordMessage message) => ExecuteAsync(message, CancellationToken.None);

    public Task ExecuteAsync(IDiscordMessage message, CancellationToken cancellationToken) =>
        useCase.ExecuteAsync(message, cancellationToken);
}
