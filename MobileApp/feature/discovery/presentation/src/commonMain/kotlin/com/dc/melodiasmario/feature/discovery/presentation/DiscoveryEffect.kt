package com.dc.melodiasmario.feature.discovery.presentation

import com.dc.melodiasmario.core.presentation.MviEffect

/** One-time terminal feedback, kept separate from persistent screen state. */
enum class DiscoveryEffect : MviEffect {

    /** The bot confirmed the queue addition. */
    Added,

    /** The personal favorite was removed. */
    Removed,

    /** The bot confirmed playback changed. */
    PlaybackChanged,

    /** The operation was rejected or failed. */
    Failed,

    /** Terminal acknowledgement was not observed. */
    OutcomeUnknown
}
