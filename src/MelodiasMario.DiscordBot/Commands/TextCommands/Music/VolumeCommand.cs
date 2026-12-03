using MelodiasMario.Constants;
using MelodiasMario.Interface;
using MelodiasMario.Interface.Core;
using MelodiasMario.Interface.Discord;
using MelodiasMario.Interface.Service.Localization;
using MelodiasMario.Interface.Service.Music;
using MelodiasMario.Interface.Service.Presentation;
using MelodiasMario.Logging;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Commands.TextCommands.Music;

/// <summary>Show or set player output volume (0-200%) through the existing music facade and localized response boundaries.</summary>
/// <param name="lavaLinkService">The existing music facade executing the operation.</param>
/// <param name="userValidation">Validates requesting members before audio mutations.</param>
/// <param name="logger">Logs command invocation and completion.</param>
/// <param name="responseBuilder">Sends localized usage, rejection, and success responses.</param>
/// <param name="localizationService">Resolves command descriptions.</param>
/// <param name="commandHelper">Runs the existing user validation flow.</param>
public sealed class VolumeCommand(
    ILavaLinkService lavaLinkService,
    IUserValidationService userValidation,
    ILogger<VolumeCommand> logger,
    IResponseBuilder responseBuilder,
    ILocalizationService localizationService,
    ICommandHelper commandHelper) : ICommand
{

    /// <inheritdoc />
    public string Name => CommandNames.Volume;

    /// <inheritdoc />
    public string Description => localizationService.Get(DescriptionKey);

    /// <inheritdoc />
    public string DescriptionKey => LocalizationKeys.VolumeCommandDescription;

    /// <inheritdoc />
    public async Task ExecuteAsync(IDiscordMessage message)
    {
        logger.CommandInvoked(Name);
        var parts = message.Content.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries);
        var argument = parts.Length > 1 ? parts[1].Trim() : null;

        IDiscordMember? member = null;

        if (argument is not null)
        {
            var validation = await commandHelper.TryValidateUserAsync(userValidation, responseBuilder, message, default);

            if (validation is null)
            {
                return;
            }

            member = validation.Member;
        }

        var result = await lavaLinkService.VolumeAsync(message, member, argument, default);

        if (!result.Success)
        {
            await responseBuilder.SendValidationErrorAsync(message, result.ErrorCode ?? ValidationErrorKeys.LavalinkError, default);

            return;
        }

        await responseBuilder.SendPlaybackResultAsync(message, result);
        logger.CommandExecuted(Name);
    }
}
