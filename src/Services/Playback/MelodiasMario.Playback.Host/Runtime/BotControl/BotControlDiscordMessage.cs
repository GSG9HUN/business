using DSharpPlus.Entities;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;

namespace MelodiasMario.Playback.Host.Runtime.BotControl;

/// <summary>
/// Adapts discord message data and operations to the bot&apos;s Discord boundary.
/// </summary>
/// <param name="channel">The Discord channel used by the operation.</param>
/// <param name="author">The discord user dependency used by this boundary.</param>
internal sealed class BotControlDiscordMessage(IDiscordChannel channel, IDiscordUser author) : IDiscordMessage
{

    /// <inheritdoc />
    public ulong Id
    {
        get; set;
    }

    /// <inheritdoc />
    public string Content { get; set; } = string.Empty;

    /// <inheritdoc />
    public IDiscordChannel Channel { get; set; } = channel;

    /// <inheritdoc />
    public IDiscordUser Author { get; set; } = author;

    /// <inheritdoc />
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <inheritdoc />
    public IReadOnlyList<DiscordEmbed> Embeds { get; set; } = [];

    /// <summary>
    /// Sends a response through the wrapped message or interaction boundary.
    /// </summary>
    /// <param name="message">The message supplied for this operation.</param>
    /// <returns>A task representing completion of this operation.</returns>
    public Task RespondAsync(string message)
    {
        return Channel.SendMessageAsync(message);
    }

    /// <summary>
    /// Sends a response through the wrapped message or interaction boundary.
    /// </summary>
    /// <param name="message">The message supplied for this operation.</param>
    /// <returns>A task representing completion of this operation.</returns>
    public Task RespondAsync(DiscordEmbed message)
    {
        return Channel.SendMessageAsync(message);
    }

    /// <summary>
    /// Updates the wrapped Discord message or interaction response.
    /// </summary>
    /// <param name="builder">The builder supplied for this operation.</param>
    /// <returns>A task representing completion of this operation.</returns>
    public Task ModifyAsync(DiscordMessageBuilder builder)
    {
        return Task.CompletedTask;
    }
}
