package com.dc.melodiasmario.core.model.realtime

/**
 * Represents mobile realtime event names shared between application layers.
 */
object MobileRealtimeEventNames {
    /**
     * Bot control command created exposed by mobile realtime event names.
     */
    const val BOT_CONTROL_COMMAND_CREATED: String = "BotControlCommandCreated"

    /**
     * Bot control command started exposed by mobile realtime event names.
     */
    const val BOT_CONTROL_COMMAND_STARTED: String = "BotControlCommandStarted"

    /**
     * Bot control command succeeded exposed by mobile realtime event names.
     */
    const val BOT_CONTROL_COMMAND_SUCCEEDED: String = "BotControlCommandSucceeded"

    /**
     * Bot control command failed exposed by mobile realtime event names.
     */
    const val BOT_CONTROL_COMMAND_FAILED: String = "BotControlCommandFailed"

    /**
     * Bot control command interrupted exposed by mobile realtime event names.
     */
    const val BOT_CONTROL_COMMAND_INTERRUPTED: String = "BotControlCommandInterrupted"

    /**
     * Bot control command updated exposed by mobile realtime event names.
     */
    const val BOT_CONTROL_COMMAND_UPDATED: String = "BotControlCommandUpdated"

    /**
     * Playback snapshot changed exposed by mobile realtime event names.
     */
    const val PLAYBACK_SNAPSHOT_CHANGED: String = "PlaybackSnapshotChanged"

    /** A committed absolute volume percentage. */
    const val VOLUME_CHANGED: String = "VolumeChanged"

    /**
     * Current track changed exposed by mobile realtime event names.
     */
    const val CURRENT_TRACK_CHANGED: String = "CurrentTrackChanged"

    /**
     * Playback started exposed by mobile realtime event names.
     */
    const val PLAYBACK_STARTED: String = "PlaybackStarted"

    /**
     * Playback paused exposed by mobile realtime event names.
     */
    const val PLAYBACK_PAUSED: String = "PlaybackPaused"

    /**
     * Playback resumed exposed by mobile realtime event names.
     */
    const val PLAYBACK_RESUMED: String = "PlaybackResumed"

    /** The current track was restarted from the beginning. */
    const val PLAYBACK_RESTARTED: String = "PlaybackRestarted"

    /**
     * Playback stopped exposed by mobile realtime event names.
     */
    const val PLAYBACK_STOPPED: String = "PlaybackStopped"

    /**
     * Playback skipped exposed by mobile realtime event names.
     */
    const val PLAYBACK_SKIPPED: String = "PlaybackSkipped"

    /**
     * Playback previous started exposed by mobile realtime event names.
     */
    const val PLAYBACK_PREVIOUS_STARTED: String = "PlaybackPreviousStarted"

    /**
     * Repeat mode changed exposed by mobile realtime event names.
     */
    const val REPEAT_MODE_CHANGED: String = "RepeatModeChanged"

    /**
     * Playback position changed exposed by mobile realtime event names.
     */
    const val PLAYBACK_POSITION_CHANGED: String = "PlaybackPositionChanged"

    /**
     * Playback load failed exposed by mobile realtime event names.
     */
    const val PLAYBACK_LOAD_FAILED: String = "PlaybackLoadFailed"

    /**
     * Queue snapshot changed exposed by mobile realtime event names.
     */
    const val QUEUE_SNAPSHOT_CHANGED: String = "QueueSnapshotChanged"

    /**
     * Queue items added exposed by mobile realtime event names.
     */
    const val QUEUE_ITEMS_ADDED: String = "QueueItemsAdded"

    /**
     * Queue item removed exposed by mobile realtime event names.
     */
    const val QUEUE_ITEM_REMOVED: String = "QueueItemRemoved"

    /**
     * Queue cleared exposed by mobile realtime event names.
     */
    const val QUEUE_CLEARED: String = "QueueCleared"

    /**
     * Queue shuffled exposed by mobile realtime event names.
     */
    const val QUEUE_SHUFFLED: String = "QueueShuffled"

    /**
     * Queue item moved exposed by mobile realtime event names.
     */
    const val QUEUE_ITEM_MOVED: String = "QueueItemMoved"

    /**
     * Queue item claimed exposed by mobile realtime event names.
     */
    const val QUEUE_ITEM_CLAIMED: String = "QueueItemClaimed"

    /**
     * Repeat list snapshot changed exposed by mobile realtime event names.
     */
    const val REPEAT_LIST_SNAPSHOT_CHANGED: String = "RepeatListSnapshotChanged"

    /**
     * Guild bot status changed exposed by mobile realtime event names.
     */
    const val GUILD_BOT_STATUS_CHANGED: String = "GuildBotStatusChanged"

    /**
     * Bot joined voice channel exposed by mobile realtime event names.
     */
    const val BOT_JOINED_VOICE_CHANNEL: String = "BotJoinedVoiceChannel"

    /**
     * Bot left voice channel exposed by mobile realtime event names.
     */
    const val BOT_LEFT_VOICE_CHANNEL: String = "BotLeftVoiceChannel"

    /**
     * Bot voice user count changed exposed by mobile realtime event names.
     */
    const val BOT_VOICE_USER_COUNT_CHANGED: String = "BotVoiceUserCountChanged"

    /**
     * Audio effects snapshot changed exposed by mobile realtime event names.
     */
    const val AUDIO_EFFECTS_SNAPSHOT_CHANGED: String = "AudioEffectsSnapshotChanged"

    /**
     * Audio effects changed exposed by mobile realtime event names.
     */
    const val AUDIO_EFFECTS_CHANGED: String = "AudioEffectsChanged"

    /**
     * Audio effect presets changed exposed by mobile realtime event names.
     */
    const val AUDIO_EFFECT_PRESETS_CHANGED: String = "AudioEffectPresetsChanged"

    /**
     * Server settings changed exposed by mobile realtime event names.
     */
    const val SERVER_SETTINGS_CHANGED: String = "ServerSettingsChanged"

    /**
     * Playlist created exposed by mobile realtime event names.
     */
    const val PLAYLIST_CREATED: String = "PlaylistCreated"

    /**
     * Playlist updated exposed by mobile realtime event names.
     */
    const val PLAYLIST_UPDATED: String = "PlaylistUpdated"

    /**
     * Playlist deleted exposed by mobile realtime event names.
     */
    const val PLAYLIST_DELETED: String = "PlaylistDeleted"

    /**
     * Playlist tracks changed exposed by mobile realtime event names.
     */
    const val PLAYLIST_TRACKS_CHANGED: String = "PlaylistTracksChanged"

    /**
     * Favorites changed exposed by mobile realtime event names.
     */
    const val FAVORITES_CHANGED: String = "FavoritesChanged"

    /**
     * Guild list changed exposed by mobile realtime event names.
     */
    const val GUILD_LIST_CHANGED: String = "GuildListChanged"

    /**
     * Guild access changed exposed by mobile realtime event names.
     */
    const val GUILD_ACCESS_CHANGED: String = "GuildAccessChanged"

    /**
     * Playback state changed exposed by mobile realtime event names.
     */
    const val PLAYBACK_STATE_DELTA: String = "PlaybackStateDelta"

    /**
     * Repeat mode changed exposed by mobile realtime event names.
     */
    const val REPEAT_MODE_DELTA: String = "RepeatModeDelta"

    /**
     * Queue changed exposed by mobile realtime event names.
     */
    const val QUEUE_DELTA: String = "QueueDelta"

    /**
     * Verifies the queue revision after an incremental update.
     */
    const val QUEUE_REVISION: String = "QueueRevision"
}
