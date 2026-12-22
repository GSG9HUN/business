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
     * Queue snapshot changed exposed by mobile realtime event names.
     */
    const val QUEUE_SNAPSHOT_CHANGED: String = "QueueSnapshotChanged"

    /**
     * Guild bot status changed exposed by mobile realtime event names.
     */
    const val GUILD_BOT_STATUS_CHANGED: String = "GuildBotStatusChanged"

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
}
