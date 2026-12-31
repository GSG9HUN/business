package com.dc.melodiasmario.core.presentation.feedback

import com.dc.melodiasmario.core.model.botcontrol.BotControlCommandTypes
import com.dc.melodiasmario.core.model.realtime.RealtimeEventNames

/** The events that can confirm each local success. Ambiguous commands keep their local wording. */
enum class FeedbackOperation(vararg val events: String) {
    Volume(RealtimeEventNames.VOLUME_CHANGED),
    Seek(RealtimeEventNames.PLAYBACK_POSITION_CHANGED),
    Pause(RealtimeEventNames.PLAYBACK_PAUSED),
    Resume(RealtimeEventNames.PLAYBACK_RESUMED),
    Next(RealtimeEventNames.PLAYBACK_STARTED, RealtimeEventNames.CURRENT_TRACK_CHANGED, RealtimeEventNames.PLAYBACK_STOPPED),
    Previous(RealtimeEventNames.PLAYBACK_PREVIOUS_STARTED),
    Join(RealtimeEventNames.BOT_JOINED_VOICE_CHANNEL),
    Repeat(RealtimeEventNames.REPEAT_MODE_CHANGED),
    Add(RealtimeEventNames.QUEUE_ITEMS_ADDED),
    Remove(RealtimeEventNames.QUEUE_ITEM_REMOVED),
    Clear(RealtimeEventNames.QUEUE_CLEARED),
    Shuffle(RealtimeEventNames.QUEUE_SHUFFLED),
    Move(RealtimeEventNames.QUEUE_ITEM_MOVED),
    Favorites(RealtimeEventNames.FAVORITES_CHANGED),
    Effects(RealtimeEventNames.AUDIO_EFFECTS_CHANGED),
    Presets(RealtimeEventNames.AUDIO_EFFECT_PRESETS_CHANGED),
    Settings(RealtimeEventNames.SERVER_SETTINGS_CHANGED),
    CreatePlaylist(RealtimeEventNames.PLAYLIST_CREATED),
    UpdatePlaylist(RealtimeEventNames.PLAYLIST_UPDATED),
    DeletePlaylist(RealtimeEventNames.PLAYLIST_DELETED),
    PlaylistTracks(RealtimeEventNames.PLAYLIST_TRACKS_CHANGED);

    companion object {
        /** Unrelated successes and errors are never suppressed. */
        fun fromCommand(commandType: String): FeedbackOperation? = when (commandType) {
            BotControlCommandTypes.SET_VOLUME -> Volume
            BotControlCommandTypes.SEEK -> Seek
            BotControlCommandTypes.PAUSE -> Pause
            BotControlCommandTypes.RESUME -> Resume
            BotControlCommandTypes.SKIP -> Next
            BotControlCommandTypes.PREVIOUS -> Previous
            BotControlCommandTypes.REPEAT, BotControlCommandTypes.REPEAT_LIST -> Repeat
            BotControlCommandTypes.PLAY, BotControlCommandTypes.LOAD_PLAYLIST -> Add
            BotControlCommandTypes.ADD_SONG -> PlaylistTracks
            BotControlCommandTypes.IMPORT_PLAYLIST -> CreatePlaylist
            BotControlCommandTypes.GUILD_SETTINGS -> Settings
            BotControlCommandTypes.AUDIO_EFFECTS -> Effects
            BotControlCommandTypes.REMOVE -> Remove
            BotControlCommandTypes.CLEAR -> Clear
            BotControlCommandTypes.SHUFFLE -> Shuffle
            BotControlCommandTypes.MOVE_TO_INDEX -> Move
            BotControlCommandTypes.JOIN -> Join
            else -> null
        }
    }
}
