using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Commands;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;
using MelodiasMario.Playback.Host.Hosting.Logging;
using MelodiasMario.Playback.Host.Runtime.Music.Controls;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Host.Discord.Features.MusicSettings.Commands;

/// <summary>Routes music-config through the guild music-control service.</summary>
/// <param name="service">Executes guild controls and validation.</param>
/// <param name="localization">Resolves the command description.</param>
/// <param name="responses">Presents localized outcomes.</param>
/// <param name="logger">Records command invocation.</param>
public sealed class MusicConfigCommand(
    MusicControlSettingsService service,
    ILocalizationService localization,
    IResponseBuilder responses,
    ILogger<MusicConfigCommand> logger) : ICommand
{

    /// <inheritdoc />
    public string Name => CommandNames.MusicConfig;

    /// <inheritdoc />
    public string Description => localization.Get(DescriptionKey);

    /// <inheritdoc />
    public string DescriptionKey => LocalizationKeys.MusicConfigDescription;

    /// <inheritdoc />
    public async Task ExecuteAsync(IDiscordMessage message)
    {
        logger.CommandInvoked(Name);
        var parts = message.Content.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries);
        var result = await service.ConfigureAsync(message, parts.Length == 2 ? parts[1] : string.Empty);

        if (!result.Success)
        {
            if (result.ErrorCode == LocalizationKeys.MusicConfigUsage)
            {
                await responses.SendUsageAsync(message, Name);
                return;
            }

            await responses.SendValidationErrorAsync(message, result.ErrorCode ?? ValidationErrorKeys.LavalinkError, default);

            return;
        }

        await responses.SendPlaybackResultAsync(message, result);
        logger.CommandExecuted(Name);
    }
}
