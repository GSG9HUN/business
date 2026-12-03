using DSharpPlus.Entities;
using MelodiasMario.Constants;
using MelodiasMario.Helper;
using MelodiasMario.Interface.Discord;
using MelodiasMario.Interface.Service.Localization;
using MelodiasMario.Logging;
using MelodiasMario.Presentation.Embeds;
using MelodiasMario.Presentation.Results;
using MelodiasMario.Service.Presentation;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace MelodiasMario.Presentation.Messaging;

/// <summary>Owns cancellable Discord delivery, severity-prefixed bounded fallback and delivery logging.</summary>
/// <param name="localization">Resolves localized fallback prefixes.</param>
/// <param name="logger">Retains the compatibility facade's logging category.</param>
public sealed class DiscordResponseSender(ILocalizationService localization, ILogger<ResponseBuilder>? logger = null)
{
    private const int MaxDiscordMessageLength = 2000;
    private const string FallbackOperationSuffix = ".Fallback";
    private const string ErrorPrefixKey = LocalizationKeys.ResponseErrorPrefix;
    private const string WarningPrefixKey = LocalizationKeys.ResponseWarningPrefix;
    private readonly ILogger<ResponseBuilder> _logger = logger ?? NullLogger<ResponseBuilder>.Instance;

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

    /// <summary>
    /// Adds a localized severity prefix to a formatted response.
    /// </summary>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="prefixKey">The prefix key supplied for this operation.</param>
    /// <param name="text">The text supplied for this operation.</param>
    /// <returns>The formatted, serialized, or resolved text value.</returns>
    private string FormatWithPrefix(IDiscordMessage message, string prefixKey, string text)
    {
        var prefix = GetForMessage(message, prefixKey);
        return prefix == prefixKey ? text : $"{prefix}{text}";
    }

    /// <summary>Attempts embed delivery and falls back to bounded plain text after a non-cancellation failure.</summary>
    public async Task SafeRespondAsync(
        IDiscordMessage message,
        DiscordEmbed embed,
        string operation,
        CancellationToken cancellationToken
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            await message.RespondAsync(embed)
                .WaitAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.ResponseSendFailed(exception, operation);
            var fallback = string.IsNullOrWhiteSpace(embed.Description) ? embed.Title ?? string.Empty : embed.Description;

            if (string.IsNullOrWhiteSpace(fallback))
            {
                return;
            }

            fallback = operation switch
            {
                nameof(DiscordResultPresenter.SendWarningAsync) => FormatWithPrefix(message, WarningPrefixKey, fallback),
                nameof(DiscordResultPresenter.SendValidationErrorAsync)
                    when embed.Color?.Value == DiscordEmbedFactory.WarningColor.Value
                    => FormatWithPrefix(message, WarningPrefixKey, fallback),
                nameof(DiscordResultPresenter.SendErrorAsync) or nameof(DiscordResultPresenter.SendValidationErrorAsync)
                    => FormatWithPrefix(message, ErrorPrefixKey, fallback),
                _ => fallback
            };

            await SafeRespondAsync(
                message,
                DiscordTextSanitizer.Truncate(fallback, MaxDiscordMessageLength),
                operation + FallbackOperationSuffix,
                cancellationToken
            );
        }
    }

    /// <summary>
    /// Attempts a command response while containing Discord delivery failures.
    /// </summary>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="text">The text supplied for this operation.</param>
    /// <param name="operation">The operation supplied for this operation.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>A task representing completion of this operation.</returns>
    private async Task SafeRespondAsync(
        IDiscordMessage message,
        string text,
        string operation,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            await message.RespondAsync(text)
                .WaitAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.ResponseSendFailed(exception, operation);
        }
    }
}
