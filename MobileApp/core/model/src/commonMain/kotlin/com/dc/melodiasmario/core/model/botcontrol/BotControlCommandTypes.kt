package com.dc.melodiasmario.core.model.botcontrol

/**
 * Defines command types recognized by the mobile application.
 */
object BotControlCommandTypes {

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
}
