using DSharpPlus;
using MelodiasMario.Playback.Core.BotCommands;
using MelodiasMario.Playback.Core.BotCommands.Models;
using MelodiasMario.Playback.Host.Discord.Common.Adapters;
using MelodiasMario.Playback.Host.Runtime.Abstractions.Service.BotControl;

namespace MelodiasMario.Playback.Host.Runtime.BotControl;

internal sealed class BotControlRuntimeResolver(DiscordClient discordClient) : IBotControlRuntimeResolver
{
    /// <summary>
    /// Resolves Discord adapters needed to execute a mobile command in its selected channels.
    /// </summary>
    /// <param name="command">The command supplied for this operation.</param>
    /// <param name="context">The context supplied for this operation.</param>
    /// <param name="cancellationToken">Cancels waiting and supported downstream I/O; owned cleanup completes independently.</param>
    /// <returns>The asynchronous operation result, including its status or value when completed.</returns>
    public async Task<BotControlRuntimeContext?> ResolveAsync(
        BotControlCommandRecord command,
        BotControlExecutionContext context,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (context.TextChannelId is null)
        {
            return null;
        }

        var guild = await BotControlDiscordChannelResolver.TryGetGuildAsync(discordClient, command.GuildId, cancellationToken);

        if (guild is null)
        {
            return null;
        }

        var channel = await BotControlDiscordChannelResolver.TryGetGuildChannelAsync(guild, context.TextChannelId.Value, cancellationToken);

        if (channel is null
            || !BotControlDiscordChannelResolver.IsMessageCapableChannel(channel))
        {
            return null;
        }

        var member = guild.Members.TryGetValue(command.UserId, out var cachedMember) ? cachedMember : await guild.GetMemberAsync(command.UserId)
            .WaitAsync(cancellationToken);

        if (context.VoiceChannelId is null)
        {
            return null;
        }

        var voiceChannel = await BotControlDiscordChannelResolver.TryGetGuildChannelAsync(guild, context.VoiceChannelId.Value, cancellationToken);

        if (!BotControlDiscordChannelResolver.IsVoiceCapableChannel(voiceChannel))
        {
            return null;
        }

        var wrappedChannel = new DiscordChannelWrapper(channel, guild: guild);
        var wrappedMember = new BotControlDiscordMember(member, new DiscordChannelWrapper(voiceChannel!, guild: guild));
        var message = new BotControlDiscordMessage(wrappedChannel, new DiscordUserWrapper(member));
        return new BotControlRuntimeContext(message, wrappedMember);
    }
}
