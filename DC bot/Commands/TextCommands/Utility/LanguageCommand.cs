using DC_bot.Constants;
using DC_bot.Exceptions.Localization;
using DC_bot.Interface;
using DC_bot.Interface.Core;
using DC_bot.Interface.Discord;
using DC_bot.Interface.Service.Localization;
using DC_bot.Interface.Service.Presentation;
using DC_bot.Logging;
using DC_bot.Service.Localization;
using MelodiasMario.Identity.Core.Language;
using MelodiasMario.Identity.Core.Language.UseCases;
using Microsoft.Extensions.Logging;

namespace DC_bot.Commands.TextCommands.Utility;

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
    private readonly IdentityLanguageClient? _identityLanguageClient;
    private readonly SetGuildLanguageUseCase _setGuildLanguageUseCase;

    public LanguageCommand(
        ILogger<LanguageCommand> logger,
        IUserValidationService userValidationService,
        IResponseBuilder responseBuilder,
        ILocalizationService localizationService,
        ICommandHelper commandHelper,
        SetGuildLanguageUseCase setGuildLanguageUseCase,
        IdentityLanguageClient? identityLanguageClient = null)
    {
        _identityLanguageClient = identityLanguageClient;
        _logger = logger;
        _userValidationService = userValidationService;
        _responseBuilder = responseBuilder;
        _localizationService = localizationService;
        _commandHelper = commandHelper;
        _setGuildLanguageUseCase = setGuildLanguageUseCase;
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
            if (_identityLanguageClient is null)
            {
                _setGuildLanguageUseCase.Execute(message.Channel.Guild.Id, normalized);
            }
            else
            {
                await _identityLanguageClient.SaveAsync(message.Channel.Guild.Id, message.Author.Id, normalized, default);
            }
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
