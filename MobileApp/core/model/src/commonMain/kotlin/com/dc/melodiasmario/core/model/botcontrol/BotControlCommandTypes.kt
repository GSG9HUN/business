package com.dc.melodiasmario.core.model.botcontrol

/**
 * Defines command types recognized by the mobile application.
 */
object BotControlCommandTypes {

    /** Updates guild playback settings. */
    const val GUILD_SETTINGS: String = "guildSettings"

    /** Applies sound settings or changes a preset. */
    const val AUDIO_EFFECTS: String = "audioEffects"

    const val JOIN: String = "join"

    const val PLAY: String = "play"
    const val PAUSE: String = "pause"
    const val RESUME: String = "resume"
    const val SKIP: String = "skip"
    const val PREVIOUS: String = "previous"
    const val SEEK: String = "seek"
    const val SET_VOLUME: String = "setVolume"

    const val REPEAT: String = "repeat"
    const val REPEAT_LIST: String = "repeatList"

    const val CLEAR: String = "clear"
    const val REMOVE: String = "remove"
    const val SHUFFLE: String = "shuffle"
    const val MOVE_TO_INDEX: String = "moveToIndex"

    /** Imports a playlist into the guild catalog. */
    const val IMPORT_PLAYLIST: String = "savePlaylist"

    /** Adds the contents of a playlist to the queue. */
    const val LOAD_PLAYLIST: String = "loadPlaylist"

    /** Appends a track to a saved playlist. */
    const val ADD_SONG: String = "addSong"
}
