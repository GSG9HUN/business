using DC_bot.Interface.Discord;

namespace DC_bot.Service.Music.Lifecycle.Connections;

/// <summary>Reads Discord state through the existing bot's member and channel wrappers.</summary>
internal static class DiscordVoiceContextProvider
{
    internal static async Task<(IDiscordMember Member, IDiscordChannel? Channel)> GetMemberVoiceAsync(
        IDiscordMessage message, CancellationToken cancellationToken)
    {
        var member = await message.Channel.Guild.GetMemberAsync(message.Author.Id).WaitAsync(cancellationToken);
        return (member, member.VoiceState?.Channel);
    }

    /// <summary>
    /// Counts voice-channel users represented in available Discord state.
    /// </summary>
    /// <param name="channel">The Discord channel used by the operation.</param>
    /// <returns>The value produced for the supplied operation context.</returns>
    internal static int GetVoiceUserCount(IDiscordChannel channel)
    {
        try
        {
            return channel.ToDiscordChannel().Users?.Count ?? 0;
        }
        catch
        {
            return 0;
        }
    }

}
