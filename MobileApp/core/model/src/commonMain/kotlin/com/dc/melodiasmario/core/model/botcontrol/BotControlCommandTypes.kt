package com.dc.melodiasmario.core.model.botcontrol

/**
 * Represents bot control command types shared between application layers.
 */
object BotControlCommandTypes {

    /** Changes the guild server output volume. */
    const val SET_VOLUME: String = "set_volume"
    /**
     * Play exposed by bot control command types.
     */
    const val PLAY: String = "play"

    /**
     * Pause exposed by bot control command types.
     */
    const val PAUSE: String = "pause"

    /**
     * Resume exposed by bot control command types.
     */
    const val RESUME: String = "resume"

    /**
     * Skip exposed by bot control command types.
     */
    const val SKIP: String = "skip"

    /**
     * Previous exposed by bot control command types.
     */
    const val PREVIOUS: String = "previous"

    /** Seeks the playback attempt captured by a completed gesture. */
    const val SEEK: String = "seek"

    /**
     * Clear exposed by bot control command types.
     */
    const val CLEAR: String = "clear"

    /**
     * Remove exposed by bot control command types.
     */
    const val REMOVE: String = "remove"

    /**
     * Shuffle exposed by bot control command types.
     */
    const val SHUFFLE: String = "shuffle"

    /**
     * Move to index exposed by bot control command types.
     */
    const val MOVE_TO_INDEX: String = "moveToIndex"

    /**
     * Repeat exposed by bot control command types.
     */
    const val REPEAT: String = "repeat"

    /**
     * Repeat list exposed by bot control command types.
     */
    const val REPEAT_LIST: String = "repeatList"

    /**
     * Connects the bot to the requesting user's voice channel.
     */
    const val JOIN: String = "join"
}
