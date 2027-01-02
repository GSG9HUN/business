using MelodiasMario.Playback.Core.Realtime;

namespace MelodiasMario.Playback.Persistence.Messaging;

/// <summary>
/// Resolves the independently versioned state stream of an outbox event.
/// </summary>
internal static class OutboxStreamResolver
{
    /// <summary>Channel shared by playback state and volume events.</summary>
    internal const string PlaybackChannel = "playback_state_updates";
    private const string QueueChannel = "queue_updates";
    private const string AudioEffectsChannel = "audio_effects_updates";
    private const string ServerSettingsChannel = "server_settings_updates";
    private const string BotStatusChannel = "guild_bot_status_updates";

    /// <summary>Command lifecycle events do not advance a state stream.</summary>
    internal const string CommandChannel = "bot_control_command_updates";

    /// <summary>
    /// Returns null for events that do not represent shared guild state.
    /// </summary>
    internal static string? Resolve(string channel, string eventName)
    {
        return channel switch
        {
            PlaybackChannel when eventName == PlaybackEventNames.VolumeChanged
                => PlaybackRealtimeStreams.Volume,

            PlaybackChannel => PlaybackRealtimeStreams.Playback,

            QueueChannel => PlaybackRealtimeStreams.Queue,

            AudioEffectsChannel => PlaybackRealtimeStreams.AudioEffects,

            ServerSettingsChannel => PlaybackRealtimeStreams.ServerSettings,

            BotStatusChannel => PlaybackRealtimeStreams.BotStatus,

            CommandChannel => null,

            _ => throw new InvalidOperationException(
                $"Unsupported playback outbox channel: {channel}"
            )
        };
    }
}
