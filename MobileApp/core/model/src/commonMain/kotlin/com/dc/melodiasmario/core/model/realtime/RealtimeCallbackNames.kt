package com.dc.melodiasmario.core.model.realtime

/** SignalR targets used by both native transports. Some targets are also event names. */
object RealtimeCallbackNames {
    const val PLAYBACK_SNAPSHOT_CHANGED: String = RealtimeEventNames.PLAYBACK_SNAPSHOT_CHANGED
    const val VOLUME_CHANGED: String = RealtimeEventNames.VOLUME_CHANGED
    const val QUEUE_SNAPSHOT_CHANGED: String = RealtimeEventNames.QUEUE_SNAPSHOT_CHANGED
    const val GUILD_BOT_STATUS_CHANGED: String = RealtimeEventNames.GUILD_BOT_STATUS_CHANGED
    const val AUDIO_EFFECTS_CHANGED: String = RealtimeEventNames.AUDIO_EFFECTS_CHANGED
    const val AUDIO_EFFECT_PRESETS_CHANGED: String = RealtimeEventNames.AUDIO_EFFECT_PRESETS_CHANGED
    const val SERVER_SETTINGS_CHANGED: String = RealtimeEventNames.SERVER_SETTINGS_CHANGED
    const val BOT_CONTROL_COMMAND_CREATED: String = RealtimeEventNames.BOT_CONTROL_COMMAND_CREATED
    const val BOT_CONTROL_COMMAND_STARTED: String = RealtimeEventNames.BOT_CONTROL_COMMAND_STARTED
    const val BOT_CONTROL_COMMAND_SUCCEEDED: String = RealtimeEventNames.BOT_CONTROL_COMMAND_SUCCEEDED
    const val BOT_CONTROL_COMMAND_FAILED: String = RealtimeEventNames.BOT_CONTROL_COMMAND_FAILED
    const val PLAYLIST_CREATED: String = RealtimeEventNames.PLAYLIST_CREATED
    const val PLAYLIST_UPDATED: String = RealtimeEventNames.PLAYLIST_UPDATED
    const val PLAYLIST_DELETED: String = RealtimeEventNames.PLAYLIST_DELETED
    const val PLAYLIST_TRACKS_CHANGED: String = RealtimeEventNames.PLAYLIST_TRACKS_CHANGED
    const val FAVORITES_CHANGED: String = RealtimeEventNames.FAVORITES_CHANGED
    const val GUILD_LIST_CHANGED: String = RealtimeEventNames.GUILD_LIST_CHANGED
    const val GUILD_MEMBERSHIP_CHANGED: String = RealtimeEventNames.GUILD_MEMBERSHIP_CHANGED
    const val GUILD_ACCESS_CHANGED: String = RealtimeEventNames.GUILD_ACCESS_CHANGED
    const val PLAYBACK_STATE_DELTA: String = "PlaybackStateDelta"
    const val REPEAT_MODE_DELTA: String = "RepeatModeDelta"
    const val QUEUE_DELTA: String = "QueueDelta"
    const val QUEUE_REVISION: String = "QueueRevision"
    const val AUDIO_EFFECTS_SNAPSHOT_CHANGED: String = "AudioEffectsSnapshotChanged"
}
