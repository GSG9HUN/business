using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Commands;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;
using MelodiasMario.Playback.Host.Hosting.Logging;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.Music;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Host.Discord.Features.Playback.Commands;

/// <summary>Seek to seconds, mm:ss, or hh:mm:ss through the existing music facade and localized response boundaries.</summary>
/// <param name="lavaLinkService">The existing music facade executing the operation.</param>
/// <param name="userValidation">Validates requesting members before audio mutations.</param>
/// <param name="logger">Logs command invocation and completion.</param>
/// <param name="responseBuilder">Sends localized usage, rejection, and success responses.</param>
/// <param name="localizationService">Resolves command descriptions.</param>
/// <param name="commandHelper">Runs the existing user validation flow.</param>
public sealed class SeekCommand(
    ILavaLinkService lavaLinkService,
    IUserValidationService userValidation,
    ILogger<SeekCommand> logger,
    IResponseBuilder responseBuilder,
    ILocalizationService localizationService,
    ICommandHelper commandHelper) : ICommand
{

    /// <inheritdoc />
    public string Name => CommandNames.Seek;

    /// <inheritdoc />
    public string Description => localizationService.Get(DescriptionKey);

    /// <inheritdoc />
    public string DescriptionKey => LocalizationKeys.SeekCommandDescription;

    /// <inheritdoc />
    public async Task ExecuteAsync(IDiscordMessage message)
    {
        logger.CommandInvoked(Name);
        var parts = message.Content.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries);
        var argument = parts.Length > 1 ? parts[1].Trim() : null;

        if (string.IsNullOrEmpty(argument))
        {
            await responseBuilder.SendUsageAsync(message, Name);
            return;
        }

        var validation = await commandHelper.TryValidateUserAsync(userValidation, responseBuilder, message, default);

        if (validation is null)
        {
            return;
        }

        var member = validation.Member;

        var result = await lavaLinkService.SeekAsync(message, member, argument, cancellationToken: CancellationToken.None);

        if (!result.Success)
        {
            await responseBuilder.SendValidationErrorAsync(message, result.ErrorCode ?? ValidationErrorKeys.LavalinkError, default);

            return;
        }

        await responseBuilder.SendPlaybackResultAsync(message, result);
        logger.CommandExecuted(Name);
    }
}
