namespace MelodiasMario.Playback.Host.Discord.Common.Constants;

/// <summary>
///     Contains all validation error keys used for user and system validation.
/// </summary>
public static class ValidationErrorKeys
{

    /// <summary>
    /// The localization lookup key <c>user_not_in_a_voice_channel</c> used for user not in voice channel.
    /// </summary>
    public const string UserNotInVoiceChannel = "user_not_in_a_voice_channel";

    /// <summary>
    /// The localization lookup key <c>lavalink_error</c> used for lavalink error.
    /// </summary>
    public const string LavalinkError = "lavalink_error";

    /// <summary>
    /// The localization lookup key <c>bot_is_not_connected_error</c> used for bot is not connected error.
    /// </summary>
    public const string BotIsNotConnectedError = "bot_is_not_connected_error";

    /// <summary>
    /// The localization lookup key <c>playback_state_pending</c> used for playback state pending.
    /// </summary>
    public const string PlaybackStatePending = "playback_state_pending";

    /// <summary>
    /// The localization lookup key <c>playback_outcome_unknown</c> used for playback outcome unknown.
    /// </summary>
    public const string PlaybackOutcomeUnknown = "playback_outcome_unknown";

    /// <summary>
    /// The localization lookup key <c>playback_superseded</c> used for playback superseded.
    /// </summary>
    public const string PlaybackSuperseded = "playback_superseded";

    /// <summary>
    /// The localization lookup key <c>playback_busy</c> used for playback busy.
    /// </summary>
    public const string PlaybackBusy = "playback_busy";

    /// <summary>The localization key for an enqueue rejected by the free guild queue capacity.</summary>
    public const string QueueCapacityExceeded = "queue_capacity_exceeded";
}
