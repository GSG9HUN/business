using MelodiasMario.Playback.Core.Queue;

namespace MelodiasMario.Playback.Core.BotCommands;

/// <summary>
/// Defines stable realtime event names shared by persistence, API, bot, and mobile consumers.
/// </summary>
public static class MobileRealtimeEventNames
{

    /// <summary>
    /// The realtime protocol event name for bot control command created notifications.
    /// </summary>
    public const string BotControlCommandCreated = "BotControlCommandCreated";

    /// <summary>
    /// The realtime protocol event name for bot control command started notifications.
    /// </summary>
    public const string BotControlCommandStarted = "BotControlCommandStarted";

    /// <summary>
    /// The realtime protocol event name for bot control command succeeded notifications.
    /// </summary>
    public const string BotControlCommandSucceeded = "BotControlCommandSucceeded";

    /// <summary>
    /// The realtime protocol event name for bot control command failed notifications.
    /// </summary>
    public const string BotControlCommandFailed = "BotControlCommandFailed";

    /// <summary>
    /// The realtime protocol event name for playback snapshot changed notifications.
    /// </summary>
    public const string PlaybackSnapshotChanged = "PlaybackSnapshotChanged";

    /// <summary>The absolute server volume has been committed.</summary>
    public const string VolumeChanged = "VolumeChanged";

    /// <summary>
    /// The realtime protocol event name for current track changed notifications.
    /// </summary>
    public const string CurrentTrackChanged = "CurrentTrackChanged";

    /// <summary>
    /// The realtime protocol event name for playback started notifications.
    /// </summary>
    public const string PlaybackStarted = "PlaybackStarted";

    /// <summary>
    /// The realtime protocol event name for playback paused notifications.
    /// </summary>
    public const string PlaybackPaused = "PlaybackPaused";

    /// <summary>
    /// The realtime protocol event name for playback resumed notifications.
    /// </summary>
    public const string PlaybackResumed = "PlaybackResumed";

    /// <summary>
    /// The realtime protocol event name for playback stopped notifications.
    /// </summary>
    public const string PlaybackStopped = QueueEventNames.PlaybackStopped;

    /// <summary>
    /// The realtime protocol event name for playback previous started notifications.
    /// </summary>
    public const string PlaybackPreviousStarted = "PlaybackPreviousStarted";

    /// <summary>
    /// The realtime protocol event name for playback position changed notifications.
    /// </summary>
    public const string PlaybackPositionChanged = "PlaybackPositionChanged";

    /// <summary>
    /// The realtime protocol event name for playback load failed notifications.
    /// </summary>
    public const string PlaybackLoadFailed = "PlaybackLoadFailed";

    /// <summary>
    /// The realtime protocol event name for guild bot status changed notifications.
    /// </summary>
    public const string GuildBotStatusChanged = "GuildBotStatusChanged";

    /// <summary>
    /// The realtime protocol event name for bot joined voice channel notifications.
    /// </summary>
    public const string BotJoinedVoiceChannel = "BotJoinedVoiceChannel";

    /// <summary>
    /// The realtime protocol event name for bot left voice channel notifications.
    /// </summary>
    public const string BotLeftVoiceChannel = "BotLeftVoiceChannel";

    /// <summary>
    /// The realtime protocol event name for bot voice user count changed notifications.
    /// </summary>
    public const string BotVoiceUserCountChanged = "BotVoiceUserCountChanged";

    /// <summary>
    /// The realtime protocol event name for audio effects changed notifications.
    /// </summary>
    public const string AudioEffectsChanged = "AudioEffectsChanged";

    /// <summary>
    /// The realtime protocol event name for audio effect presets changed notifications.
    /// </summary>
    public const string AudioEffectPresetsChanged = "AudioEffectPresetsChanged";

    /// <summary>
    /// The realtime protocol event name for server settings changed notifications.
    /// </summary>
    public const string ServerSettingsChanged = "ServerSettingsChanged";
}
