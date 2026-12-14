using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Commands;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Errors;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;
using MelodiasMario.Playback.Host.Hosting.Logging;
using MelodiasMario.Playback.Host.Runtime.Localization;
using Microsoft.Extensions.Logging;

namespace MelodiasMario.Playback.Host.Discord.Features.Guilds.Commands;

/// <summary>
/// Adapts the language text and slash command to the guild language use case.
/// </summary>
public class LanguageCommand : ICommand
{
    private readonly ILogger<LanguageCommand> _logger;
    private readonly IUserValidationService _userValidationService;
    private readonly IResponseBuilder _responseBuilder;
    private readonly ILocalizationService _localizationService;
    private readonly ICommandHelper _commandHelper;
    private readonly IdentityLanguageClient _identityLanguageClient;

    public LanguageCommand(
        ILogger<LanguageCommand> logger,
        IUserValidationService userValidationService,
        IResponseBuilder responseBuilder,
        ILocalizationService localizationService,
        ICommandHelper commandHelper,
        IdentityLanguageClient identityLanguageClient)
    {
        _identityLanguageClient = identityLanguageClient;
        _logger = logger;
        _userValidationService = userValidationService;
        _responseBuilder = responseBuilder;
        _localizationService = localizationService;
        _commandHelper = commandHelper;
    }

    public string Name => CommandNames.Language;

    public string Description => _localizationService.Get(DescriptionKey);

    public string DescriptionKey => LocalizationKeys.LanguageCommandDescription;

    public async Task ExecuteAsync(IDiscordMessage message)
    {
        _logger.CommandInvoked(Name);

        if (_userValidationService.IsBotUser(message))
        {
            return;
        }

        var language = await _commandHelper.TryGetArgumentAsync(
            message,
            _responseBuilder,
            _logger,
            Name,
            default);

        if (language is null)
        {
            return;
        }

        // Reject malformed arguments before accessing the Discord guild context.
        if (!LanguageCode.TryNormalize(language, out var normalized))
        {
            await _responseBuilder.SendValidationErrorAsync(
                message,
                LocalizationKeys.LanguageCommandInvalidLanguage,
                default);

            return;
        }

        try
        {
            await _identityLanguageClient.SaveAsync(message.Channel.Guild.Id, message.Author.Id, normalized, default);
        }
        catch (LocalizationException ex)
        {
            _logger.CommandExecutionFailed(ex, Name);
            await _responseBuilder.SendErrorAsync(message, LocalizationKeys.LanguageCommandError);

            return;
        }

        await _responseBuilder.SendSuccessAsync(message, LocalizationKeys.LanguageCommandResponse);

        _logger.CommandExecuted(Name);
    }
}
