using MelodiasMario.MobileGateway.Public.Realtime.Listening;
using MelodiasMario.MobileGateway.Public.Realtime.Publishing.Interface;
using MelodiasMario.MobileGateway.Realtime.Publishing;

namespace MelodiasMario.MobileGateway.Realtime.Listening;

/// <summary>
/// Consumes playback events from the Playback service and publishes them to the appropriate guild subscribers, handling gaps and recovery as needed.
/// </summary>
/// <param name="bridge">The playback command bridge.</param>
/// <param name="guilds">The guild realtime publisher.</param>
/// <param name="commands">The bot control realtime publisher.</param>
public sealed class PlaybackEventConsumer(IPlaybackCommandBridge bridge, IGuildRealtimePublisher guilds, BotControlRealtimePublisher commands)
{
    /// <summary>
    /// Drains playback events from the Playback service for a specific guild and cursor, publishing them to authorized subscribers and handling gaps or recovery as needed.
    /// </summary>
    /// <param name="cursor">The cursor specifying the guild and version to drain.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when the operation is finished.</returns>
    /// <exception cref="InvalidDataException">Thrown when the playback stream is invalid.</exception>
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

        if (!gap && cursor.Version == page.Head && cursor.PublishedGeneration == generation)
        {
            return false;
        }

        // Only a durable gap requires recovery for all active devices.
        var recoverAll = gap || cursor.Version != page.Head;
        var publish = await guilds.CaptureAsync(
            guildId: cursor.GuildId,
            version: page.Head,
            recoverAll: recoverAll,
            cancellationToken: cancellationToken,
            playbackVersion: page.PlaybackVersion,
            queueVersion: page.QueueVersion
        );
        var fence = await bridge.PollAsync(cursor.GuildId, null, cancellationToken);

        if (fence.GuildId != cursor.GuildId || fence.Head != page.Head)
        {
            return true;
        }

        await publish(cancellationToken);

        cursor.Advance(page.Head);
        cursor.PublishedGeneration = generation;

        return false;
    }

    /// <summary>Passes the persisted operation origin only on business events.</summary>
    private Task PublishAsync(ulong guildId, PlaybackEventEnvelope item, CancellationToken cancellationToken)
    {
        return item.Channel switch
        {
            "bot_control_command_updates" when item.Command is { } command && command.GuildId == guildId =>
                commands.PublishCommandAsync(command, item.EventName, cancellationToken),

            "playback_state_updates" => guilds.PublishPlaybackAsync(
                guildId,
                item.EventName,
                item.Version,
                item.PayloadJson,
                item.StreamVersion,
                item.OriginOperationId,
                cancellationToken
            ),

            "queue_updates" => guilds.PublishQueueAsync(
                guildId,
                item.EventName,
                item.Version,
                item.StreamVersion,
                item.OriginOperationId,
                cancellationToken
            ),

            "guild_bot_status_updates" => guilds.PublishGuildBotStatusAsync(
                guildId,
                item.EventName,
                item.Version,
                item.OriginOperationId,
                cancellationToken
            ),

            "audio_effects_updates" => guilds.PublishAudioEffectsAsync(
                guildId,
                item.EventName,
                item.Version,
                item.OriginOperationId,
                cancellationToken
            ),

            "server_settings_updates" => guilds.PublishServerSettingsAsync(
                guildId,
                item.EventName,
                item.Version,
                item.OriginOperationId,
                cancellationToken
            ),

            _ => throw new InvalidDataException("Unexpected playback event.")
        };
    }
}
