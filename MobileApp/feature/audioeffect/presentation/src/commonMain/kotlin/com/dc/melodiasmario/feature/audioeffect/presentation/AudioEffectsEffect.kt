package com.dc.melodiasmario.feature.audioeffect.presentation

import com.dc.melodiasmario.core.presentation.MviEffect

/** One-time AudioEffects outcomes separated by navigation, feedback and UI responsibility. */
sealed interface AudioEffectsEffect : MviEffect {

    /** Destination changes handled exclusively by the Route. */
    sealed interface Navigation : AudioEffectsEffect {

        /** Describes the navigate to server settings outcome. */
        data object ServerSettings : Navigation

        /** Describes the navigate back outcome. */
        data object Back : Navigation
    }

    /** User feedback mapped independently from navigation. */
    sealed interface Message : AudioEffectsEffect {

        /** Describes the applied outcome. */
        data object Applied : Message

        /** Describes the preset saved outcome. */
        data object PresetSaved : Message

        /** Describes the preset deleted outcome. */
        data object PresetDeleted : Message

        /** Describes the failed outcome. */
        data object Failed : Message

        /** Describes the timed out outcome. */
        data object TimedOut : Message
    }
}
