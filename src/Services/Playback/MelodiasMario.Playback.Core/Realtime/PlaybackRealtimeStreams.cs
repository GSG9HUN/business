namespace MelodiasMario.Playback.Core.Realtime;

/// <summary>
/// Defines independent realtime state streams within a guild.
/// </summary>
public static class PlaybackRealtimeStreams
{
    public const string Playback = "playback";
    public const string Queue = "queue";
    public const string Volume = "volume";
    public const string AudioEffects = "audio_effects";
    public const string ServerSettings = "server_settings";
    public const string BotStatus = "bot_status";
}
