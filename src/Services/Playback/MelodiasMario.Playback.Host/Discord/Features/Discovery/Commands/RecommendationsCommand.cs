using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Commands;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;
using MelodiasMario.Playback.Host.Hosting.Logging;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music.Discovery;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Host.Discord.Features.Discovery.Commands;

/// <summary>Routes recommendations through the shared discovery service and localized result presentation.</summary>
/// <param name="service">Executes the discovery behavior with its ownership and validation rules.</param>
/// <param name="localization">Resolves the command description.</param>
/// <param name="responses">Presents localized success and validation results.</param>
/// <param name="logger">Records command invocation and completion.</param>
public sealed class RecommendationsCommand(
    IRecommendationService service,
    ILocalizationService localization,
    IResponseBuilder responses,
    ILogger<RecommendationsCommand> logger) : ICommand
{

    /// <inheritdoc />
    public string Name => CommandNames.Recommendations;

    /// <inheritdoc />
    public string Description => localization.Get(DescriptionKey);

    /// <inheritdoc />
    public string DescriptionKey => LocalizationKeys.RecommendationsCommandDescription;

    /// <inheritdoc />
    public async Task ExecuteAsync(IDiscordMessage message)
    {
        logger.CommandInvoked(Name);
        var parts = message.Content.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries);
        var result = await service.ExecuteAsync(message, parts.Length == 2 ? parts[1] : string.Empty);

        if (!result.Success)
        {
            await responses.SendValidationErrorAsync(message, result.ErrorCode ?? ValidationErrorKeys.LavalinkError, default);

            return;
        }

        await responses.SendPlaybackResultAsync(message, result);
        logger.CommandExecuted(Name);
    }
}
