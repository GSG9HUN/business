using DSharpPlus.Entities;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Discord.Common.Constants;
using MelodiasMario.Playback.Host.Discord.Common.Localization;
using MelodiasMario.Playback.Host.Discord.Common.Presentation;

namespace MelodiasMario.Playback.Host.Discord.Common.Reactions;

/// <summary>
/// Maps supported reaction emojis to music controls and localized responses.
/// </summary>
/// <param name="lavaLinkService">The lava link service dependency used by this boundary.</param>
/// <param name="localizationService">The localization service dependency used by this boundary.</param>
/// <param name="responseBuilder">Creates localized embeds through the shared presentation boundary.</param>
public sealed class ReactionActionDispatcher(
    IReactionPlayback lavaLinkService,
    ILocalizationService localizationService,
    IResponseBuilder responseBuilder)
{

    /// <summary>
    /// Dispatches the added operation to its resolved service handler.
    /// </summary>
    /// <param name="emojiName">The emoji name supplied for this operation.</param>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="member">The member whose guild and voice context are used by the operation.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>A task representing completion of this operation.</returns>
    public async Task DispatchAddedAsync(
        string emojiName,
        IDiscordMessage message,
        IDiscordMember member,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        switch (ReactionControlEmojis.Normalize(emojiName))
        {
            case ReactionControlEmojis.PauseEmojiName:
                await lavaLinkService.PauseAsync(message, member, cancellationToken);
                break;
            case ReactionControlEmojis.ResumeEmojiName:
                await lavaLinkService.ResumeAsync(message, member, cancellationToken);
                break;
            case ReactionControlEmojis.SkipEmojiName:
                await lavaLinkService.SkipAsync(message, member, cancellationToken);
                break;
            case ReactionControlEmojis.RepeatEmojiName:
                //TODO repeat implementation:
                await message.RespondAsync(responseBuilder.CreateEmbed(message.Channel.Guild.Id,
                    localizationService.Get(message.Channel.Guild.Id, LocalizationKeys.ReactionHandlerRepeatOn),
                    DiscordColor.Green, LocalizationKeys.ResponseSuccessTitle))
                    .WaitAsync(cancellationToken);
                break;
        }
    }

    /// <summary>
    /// Dispatches the removed operation to its resolved service handler.
    /// </summary>
    /// <param name="emojiName">The emoji name supplied for this operation.</param>
    /// <param name="message">The message supplying command context and the response channel.</param>
    /// <param name="member">The member whose guild and voice context are used by the operation.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>A task representing completion of this operation.</returns>
    public async Task DispatchRemovedAsync(
        string emojiName,
        IDiscordMessage message,
        IDiscordMember member,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        switch (ReactionControlEmojis.Normalize(emojiName))
        {
            case ReactionControlEmojis.PauseEmojiName:
                await lavaLinkService.ResumeAsync(message, member, cancellationToken);
                break;
            case ReactionControlEmojis.ResumeEmojiName:
                await lavaLinkService.PauseAsync(message, member, cancellationToken);
                break;
            case ReactionControlEmojis.SkipEmojiName:
                await lavaLinkService.SkipAsync(message, member, cancellationToken);
                break;
            case ReactionControlEmojis.RepeatEmojiName:
                //TODO repeat implementation:
                await message.RespondAsync(responseBuilder.CreateEmbed(message.Channel.Guild.Id,
                    localizationService.Get(message.Channel.Guild.Id, LocalizationKeys.ReactionHandlerRepeatOff),
                    DiscordColor.Green, LocalizationKeys.ResponseSuccessTitle))
                    .WaitAsync(cancellationToken);
                break;
        }
    }
}
