package com.dc.melodiasmario.core.model.playbackmonitor

import com.dc.melodiasmario.core.model.botcontrol.BotControlCommandTypes

/** Independently readable resources owned by the shared playback monitor. */
enum class RefreshTarget {
    Playback,
    Volume,
    Queue,
    Guild;

    companion object {
        /** Returns the resources that may have changed even when the outcome is unknown. */
        fun forCommand(type: String): Set<RefreshTarget> {
            return when (type) {
                BotControlCommandTypes.MOVE_TO_INDEX,
                BotControlCommandTypes.SHUFFLE -> setOf(Queue)

                BotControlCommandTypes.SET_VOLUME -> setOf(Volume)

                BotControlCommandTypes.REMOVE,
                BotControlCommandTypes.CLEAR,
                BotControlCommandTypes.SKIP,
                BotControlCommandTypes.PREVIOUS -> setOf(Playback, Queue)

                BotControlCommandTypes.PAUSE,
                BotControlCommandTypes.RESUME,
                BotControlCommandTypes.REPEAT,
                BotControlCommandTypes.REPEAT_LIST,
                BotControlCommandTypes.SEEK -> setOf(Playback)

                BotControlCommandTypes.JOIN -> setOf(Guild, Playback, Queue)

                else -> setOf(Playback, Queue, Guild)
            }
        }
    }
}
