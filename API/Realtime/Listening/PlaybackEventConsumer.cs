using API.Realtime.Publishing.Interface;
using API.Services.Playback;
using MelodiasMario.Playback.Contracts.BotCommands.V1;

namespace API.Realtime.Listening;

/// <summary>Advance only after successful fanout. Rebuild snapshots after rejoin or retention gaps.</summary>
public sealed class PlaybackEventConsumer(
    IPlaybackCommandBridge bridge, IGuildRealtimePublisher guilds, IBotControlRealtimePublisher commands)
{
    public async Task<bool> DrainAsync(PlaybackCursor cursor, CancellationToken cancellationToken)
    {
        var generation = Volatile.Read(ref cursor.Generation);
        var page = await bridge.PollAsync(cursor.GuildId, cursor.Version, cancellationToken);
        if (page.GuildId != cursor.GuildId || page.Head < 0)
        {
            throw new InvalidDataException("Invalid playback stream.");
        }

        var initial = cursor.Version;
        var gap = page.Head < initial;
        foreach (var item in page.Events)
        {
            if (item.Version <= cursor.Version)
            {
                continue;
            }

            if (item.Version != cursor.Version + 1 || item.Version > page.Head)
            {
                gap = true;
                break;
            }

            if (!cursor.Seen(item.EventId))
            {
                await PublishAsync(cursor.GuildId, item, cancellationToken);
            }

            cursor.Advance(item.Version, item.EventId);
        }

        if (!gap && cursor.Version < page.Head && cursor.Version > initial)
        {
            return true;
        }

        if (gap || cursor.Version != page.Head || cursor.PublishedGeneration != generation)
        {
            // Buffer all three snapshots. A concurrent mutation invalidates this read before any send.
            var publish = await guilds.CaptureAsync(cursor.GuildId, cancellationToken);
            var fence = await bridge.PollAsync(cursor.GuildId, null, cancellationToken);
            if (fence.GuildId != cursor.GuildId || fence.Head != page.Head)
            {
                return true;
            }

            await publish(cancellationToken);
            cursor.Advance(page.Head);
            cursor.PublishedGeneration = generation;
        }

        return false;
    }

    private Task PublishAsync(ulong guildId, PlaybackEventEnvelope item, CancellationToken cancellationToken) =>
        item.Channel switch
        {
            "bot_control_command_updates" when item.Command is { } command && command.GuildId == guildId =>
                commands.PublishCommandAsync(MobileCommandClient.Map(command), item.EventName, cancellationToken),
            "playback_state_updates" => guilds.PublishPlaybackAsync(guildId, item.EventName, cancellationToken),
            "queue_updates" => guilds.PublishQueueAsync(guildId, item.EventName, cancellationToken),
            "guild_bot_status_updates" => guilds.PublishGuildBotStatusAsync(guildId, item.EventName, cancellationToken),
            _ => throw new InvalidDataException("Unexpected playback event.")
        };
}
