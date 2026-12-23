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
                BotControlCommandTypes.MoveToIndex,
                BotControlCommandTypes.Shuffle -> setOf(Queue)

                BotControlCommandTypes.SetVolume -> setOf(Volume)

                BotControlCommandTypes.Remove,
                BotControlCommandTypes.Clear,
                BotControlCommandTypes.Skip,
                BotControlCommandTypes.Previous -> setOf(Playback, Queue)

                BotControlCommandTypes.Pause,
                BotControlCommandTypes.Resume,
                BotControlCommandTypes.Repeat,
                BotControlCommandTypes.RepeatList,
                BotControlCommandTypes.Seek -> setOf(Playback)

                else -> setOf(Playback, Queue, Guild)
            }
        }
    }
}
