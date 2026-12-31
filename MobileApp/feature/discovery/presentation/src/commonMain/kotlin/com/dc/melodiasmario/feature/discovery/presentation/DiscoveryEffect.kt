package com.dc.melodiasmario.feature.discovery.presentation

import com.dc.melodiasmario.core.presentation.MviEffect

/** One-time Discovery outcomes separated by navigation, feedback and UI responsibility. */
sealed interface DiscoveryEffect : MviEffect {

    /** Destination changes handled exclusively by the Route. */
    sealed interface Navigation : DiscoveryEffect {

        /** Returns to the previous destination. */
        data object Back : Navigation

        /** Opens guild music preferences. */
        data object ServerSettings : Navigation
    }

    /** User feedback mapped independently from navigation. */
    sealed interface Message : DiscoveryEffect {

        /** The bot confirmed the queue addition. */
        data object Added : Message

        /** The personal favorite was removed. */
        data object Removed : Message

        /** The bot confirmed playback changed. */
        data class PlaybackChanged(val commandType: String) : Message

        /** The operation was rejected or failed. */
        data object Failed : Message

        /** Terminal acknowledgement was not observed. */
        data object OutcomeUnknown : Message
    }
}
