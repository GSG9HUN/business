using DSharpPlus.Entities;
using MelodiasMario.Configuration;
using MelodiasMario.Constants;
using MelodiasMario.Interface.Core;
using MelodiasMario.Interface.Discord;
using MelodiasMario.Interface.Service.Localization;
using MelodiasMario.Interface.Service.Music.Playback.Models;
using MelodiasMario.Presentation.Embeds;
using MelodiasMario.Presentation.Messaging;
using Microsoft.Extensions.Options;

namespace MelodiasMario.Presentation.Results;

/// <summary>Owns localized outcome, validation and usage presentation without executing business operations.</summary>
/// <param name="localization">Resolves guild-scoped response text.</param>
/// <param name="embedFactory">Builds bounded embeds.</param>
/// <param name="responseSender">Delivers embeds and the established text fallback.</param>
/// <param name="titleResolver">Selects command and outcome titles.</param>
/// <param name="botSettings">Supplies the configured command prefix.</param>
/// <param name="commandRegistry">Resolves canonical command casing for usage.</param>
public sealed class DiscordResultPresenter(
    ILocalizationService localization,
    DiscordEmbedFactory embedFactory,
    DiscordResponseSender responseSender,
    DiscordResponseTitleResolver titleResolver,
    IOptions<BotSettings>? botSettings = null,
    ICommandRegistry? commandRegistry = null
)
{
    private const string CommandUsageSuffix = "_command_usage";
    private const string DefaultCommandPrefix = "!";
    private const int CommandTokenCount = 2;

    /// <summary>
    /// Sends a localized user-validation error for the command message.
    /// </summary>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="errorKey">The error key supplied for this operation.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>A task representing completion of this operation.</returns>
    public async Task SendValidationErrorAsync(
        IDiscordMessage message,
        string errorKey,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrEmpty(errorKey))
        {
            return;
        }

        if (errorKey.EndsWith(CommandUsageSuffix, StringComparison.Ordinal))
        {
            await SendUsageAsync(message, errorKey[..^CommandUsageSuffix.Length], cancellationToken);
            return;
        }

        await responseSender.SafeRespondAsync(
            message,
            embedFactory.CreateValidationEmbed(message.Channel.Guild?.Id, errorKey),
            nameof(SendValidationErrorAsync),
            cancellationToken
        );

        if (errorKey is LocalizationKeys.VolumeCommandInvalid
            or LocalizationKeys.SeekCommandInvalid
            or LocalizationKeys.FiltersCommandInvalid
            or LocalizationKeys.BassBoostCommandInvalid
            or LocalizationKeys.FiltersParameterInvalid
            or LocalizationKeys.QueueCommandInvalid
            or LocalizationKeys.DiscoveryInvalid
            or LocalizationKeys.FiltersAdvancedInvalid
            or LocalizationKeys.FilterPresetInvalid)
        {
            var token = (message.Content ?? string.Empty).Split((char[]?)null, CommandTokenCount, StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault();
            var prefix = botSettings?.Value.Prefix ?? DefaultCommandPrefix;

            if (token is not null)
            {
                var name = token.StartsWith(prefix, StringComparison.Ordinal) ? token[prefix.Length..] : token;
                await SendUsageAsync(message, name, cancellationToken);
            }
        }
    }

    /// <summary>
    /// Sends localized usage guidance for the requested command.
    /// </summary>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="commandName">The command name supplied for this operation.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>A task representing completion of this operation.</returns>
    public async Task SendUsageAsync(IDiscordMessage message, string commandName, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (commandRegistry is not null
            && commandRegistry.TryGetCommand(commandName, out var command))
        {
            commandName = command.Name;
        }

        await responseSender.SafeRespondAsync(
            message,
            embedFactory.CreateEmbed(
                message.Channel.Guild?.Id,
                GetForMessage(message, commandName + CommandUsageSuffix, botSettings?.Value.Prefix ?? DefaultCommandPrefix),
                DiscordColor.Azure,
                LocalizationKeys.ResponseUsageTitle,
                LocalizationKeys.ResponseUsageFooter
            ),
            nameof(SendUsageAsync),
            cancellationToken
        );
    }

    /// <summary>
    /// Sends a localized success response with formatting arguments.
    /// </summary>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="localizationKey">The localization key supplied for this operation.</param>
    /// <param name="args">The args supplied for this operation.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>A task representing completion of this operation.</returns>
    public async Task SendSuccessAsync(
        IDiscordMessage message,
        string localizationKey,
        CancellationToken cancellationToken,
        params object[] args
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        await responseSender.SafeRespondAsync(
            message,
            embedFactory.CreateEmbed(
                message.Channel.Guild?.Id,
                GetForMessage(message, localizationKey, args),
                DiscordColor.Green,
                titleResolver.GetResponseTitleKey(message, localizationKey, LocalizationKeys.ResponseSuccessTitle)
            ),
            nameof(SendSuccessAsync),
            cancellationToken
        );
    }

    /// <summary>
    /// Sends a localized success response with formatting arguments.
    /// </summary>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="localizationKey">The localization key supplied for this operation.</param>
    /// <param name="args">The args supplied for this operation.</param>
    /// <returns>A task representing completion of this operation.</returns>
    public Task SendSuccessAsync(IDiscordMessage message, string localizationKey, params object[] args)
    {
        return SendSuccessAsync(message, localizationKey, CancellationToken.None, args);
    }

    /// <summary>
    /// Sends a localized warning response with formatting arguments.
    /// </summary>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="localizationKey">The localization key supplied for this operation.</param>
    /// <param name="args">The args supplied for this operation.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>A task representing completion of this operation.</returns>
    public async Task SendWarningAsync(
        IDiscordMessage message,
        string localizationKey,
        CancellationToken cancellationToken,
        params object[] args
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var text = GetForMessage(message, localizationKey, args);
        await responseSender.SafeRespondAsync(
            message,
            embedFactory.CreateEmbed(
                message.Channel.Guild?.Id,
                text,
                DiscordColor.Gold,
                titleResolver.GetResponseTitleKey(message, localizationKey, LocalizationKeys.ResponseWarningTitle)
            ),
            nameof(SendWarningAsync),
            cancellationToken
        );
    }

    /// <summary>
    /// Sends a localized warning response with formatting arguments.
    /// </summary>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="localizationKey">The localization key supplied for this operation.</param>
    /// <param name="args">The args supplied for this operation.</param>
    /// <returns>A task representing completion of this operation.</returns>
    public Task SendWarningAsync(IDiscordMessage message, string localizationKey, params object[] args)
    {
        return SendWarningAsync(message, localizationKey, CancellationToken.None, args);
    }

    /// <summary>
    /// Sends a localized error response with formatting arguments.
    /// </summary>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="localizationKey">The localization key supplied for this operation.</param>
    /// <param name="args">The args supplied for this operation.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>A task representing completion of this operation.</returns>
    public async Task SendErrorAsync(
        IDiscordMessage message,
        string localizationKey,
        CancellationToken cancellationToken,
        params object[] args
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        var text = GetForMessage(message, localizationKey, args);
        await responseSender.SafeRespondAsync(
            message,
            embedFactory.CreateEmbed(
                message.Channel.Guild?.Id,
                text,
                DiscordColor.Red,
                titleResolver.GetResponseTitleKey(message, localizationKey, LocalizationKeys.ResponseErrorTitle)
            ),
            nameof(SendErrorAsync),
            cancellationToken
        );
    }

    /// <summary>
    /// Sends a localized error response with formatting arguments.
    /// </summary>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="localizationKey">The localization key supplied for this operation.</param>
    /// <param name="args">The args supplied for this operation.</param>
    /// <returns>A task representing completion of this operation.</returns>
    public Task SendErrorAsync(IDiscordMessage message, string localizationKey, params object[] args)
    {
        return SendErrorAsync(message, localizationKey, CancellationToken.None, args);
    }

    /// <summary>
    /// Resolves guild-localized response text and context-specific guidance.
    /// </summary>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="key">The key supplied for this operation.</param>
    /// <param name="args">The args supplied for this operation.</param>
    /// <returns>The formatted, serialized, or resolved text value.</returns>
    private string GetForMessage(IDiscordMessage message, string key, params object[] args)
    {
        var guild = message.Channel.Guild;
        var text = guild is null ? localization.Get(key, args) : localization.Get(guild.Id, key, args);

        return text;
    }

    /// <summary>Presents localized information through the bounded response pipeline.</summary>
    public Task SendInfoAsync(
        IDiscordMessage message,
        string localizationKey,
        CancellationToken cancellationToken,
        params object[] args
    )
    {
        return responseSender.SafeRespondAsync(
            message,
            embedFactory.CreateEmbed(
                message.Channel.Guild?.Id,
                GetForMessage(message, localizationKey, args),
                titleKey: titleResolver.GetResponseTitleKey(message, localizationKey, LocalizationKeys.ResponseUsageTitle)
            ),
            nameof(SendInfoAsync),
            cancellationToken
        );
    }

    /// <summary>Presents localized information through the bounded response pipeline.</summary>
    public Task SendInfoAsync(IDiscordMessage message, string localizationKey, params object[] args)
    {
        return SendInfoAsync(message, localizationKey, CancellationToken.None, args);
    }

    /// <summary>Presents playback failures, warnings, information and successful changes in their existing priority order.</summary>
    public Task SendPlaybackResultAsync(
        IDiscordMessage message,
        PlaybackControlResult result,
        CancellationToken cancellationToken = default
    )
    {
        if (!result.Success)
        {
            return SendValidationErrorAsync(message, result.ErrorCode ?? ValidationErrorKeys.LavalinkError, cancellationToken);
        }

        if (result.ResponseTitleKey is { } titleKey)
        {
            var color = result.HasWarning ? DiscordColor.Gold
                : result.IsInformational ? DiscordColor.Azure : DiscordColor.Green;
            return responseSender.SafeRespondAsync(
                message,
                embedFactory.CreateEmbed(message.Channel.Guild?.Id, result.Message, color, titleKey),
                nameof(SendPlaybackResultAsync),
                cancellationToken
            );
        }

        if (result.HasWarning)
        {
            return SendWarningAsync(message, LocalizationKeys.PlaybackCommandResponse, cancellationToken, result.Message);
        }

        return result.IsInformational
            ? SendInfoAsync(message, LocalizationKeys.PlaybackCommandResponse, cancellationToken, result.Message)
            : SendSuccessAsync(message, LocalizationKeys.PlaybackCommandResponse, cancellationToken, result.Message);
    }
}
