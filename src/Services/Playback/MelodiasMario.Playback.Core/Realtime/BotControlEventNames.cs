namespace MelodiasMario.Playback.Core.Realtime;

/// <summary>Stable outbox event names for bot control.</summary>
public static class BotControlEventNames
{
    public const string BotControlCommandCreated = "BotControlCommandCreated";
    public const string BotControlCommandStarted = "BotControlCommandStarted";
    public const string BotControlCommandSucceeded = "BotControlCommandSucceeded";
    public const string BotControlCommandFailed = "BotControlCommandFailed";
}
