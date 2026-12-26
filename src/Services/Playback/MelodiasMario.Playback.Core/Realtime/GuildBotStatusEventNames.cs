namespace MelodiasMario.Playback.Core.Realtime;

/// <summary>Stable outbox event names for guild bot status.</summary>
public static class GuildBotStatusEventNames
{
    public const string GuildBotStatusChanged = "GuildBotStatusChanged";
    public const string BotJoinedVoiceChannel = "BotJoinedVoiceChannel";
    public const string BotLeftVoiceChannel = "BotLeftVoiceChannel";
    public const string BotVoiceUserCountChanged = "BotVoiceUserCountChanged";
}
