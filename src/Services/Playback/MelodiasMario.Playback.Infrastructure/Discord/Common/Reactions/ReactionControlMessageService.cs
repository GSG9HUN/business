using DSharpPlus;
using DSharpPlus.Entities;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Errors;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;
using MelodiasMario.Playback.Host.Hosting.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace MelodiasMario.Playback.Host.Discord.Common.Reactions;

/// <summary>
/// Sends track control messages and attaches supported control reactions.
/// </summary>
/// <param name="localizationService">The localization service dependency used by this boundary.</param>
/// <param name="logger">The structured logger used at this operation boundary.</param>
/// <param name="responseBuilder">Creates localized embeds through the shared presentation boundary.</param>
public sealed class ReactionControlMessageService(
    ILocalizationService localizationService,
    IResponseBuilder responseBuilder,
    ILogger? logger = null)
{
    private readonly ILogger _logger = logger ?? NullLogger<ReactionControlMessageService>.Instance;

    /// <summary>
    /// Delivers the response or control message through the selected Discord presentation boundary.
    /// </summary>
    /// <param name="textChannel">The Discord channel used by the operation.</param>
    /// <param name="client">The client supplied for this operation.</param>
    /// <param name="embed">The embed supplied for this operation.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>A task representing completion of this operation.</returns>
    public async Task SendAsync(
        IDiscordChannel textChannel,
        DiscordClient client,
        DiscordEmbed embed,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            var guildId = textChannel.Guild.Id;
            var controlText = $"{ReactionControlEmojis.PauseEmoji} - {localizationService.Get(guildId, LocalizationKeys.PauseReaction)} " + $"{ReactionControlEmojis.ResumeEmoji} - {localizationService.Get(guildId, LocalizationKeys.ResumeReaction)} " + $"{ReactionControlEmojis.SkipEmoji} - {localizationService.Get(guildId, LocalizationKeys.SkipReaction)} " + $"{ReactionControlEmojis.RepeatEmoji} - {localizationService.Get(guildId, LocalizationKeys.RepeatReaction)}";
            var builder = new DiscordMessageBuilder().AddEmbed(embed)
                .AddEmbed(responseBuilder.CreateEmbed(guildId, controlText, titleKey: LocalizationKeys.MusicControl));
            var message = await textChannel.ToDiscordChannel()
                .SendMessageAsync(builder)
                .WaitAsync(cancellationToken);
            await message.CreateReactionAsync(DiscordEmoji.FromName(client, ReactionControlEmojis.PauseEmojiName));
            await message.CreateReactionAsync(DiscordEmoji.FromName(client, ReactionControlEmojis.ResumeEmojiName));
            await message.CreateReactionAsync(DiscordEmoji.FromName(client, ReactionControlEmojis.SkipEmojiName));
            await message.CreateReactionAsync(DiscordEmoji.FromName(client, ReactionControlEmojis.RepeatEmojiName));
            _logger.ReactionControlMessageSent();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.ReactionHandlerMessageSendFailed(ex, "SendReactionControlMessage");
            throw new MessageSendException("SendReactionControlMessage", "Failed to send reaction control message", ex);
        }
    }
}
