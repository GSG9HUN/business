package com.dc.melodiasmario.feature.serversettings.presentation

import com.dc.melodiasmario.core.presentation.MviEffect

/** One-time ServerSettings outcomes separated by navigation, feedback and UI responsibility. */
sealed interface ServerSettingsEffect : MviEffect {

    /** Destination changes handled exclusively by the Route. */
    sealed interface Navigation : ServerSettingsEffect {

        /** Describes the navigate back outcome. */
        data object Back : Navigation
    }

    /** User feedback mapped independently from navigation. */
    sealed interface Message : ServerSettingsEffect {

        /** Describes the saved outcome. */
        data object Saved : Message

        /** Describes the failed outcome. */
        data object Failed : Message

        /** Describes the outcome unknown outcome. */
        data object OutcomeUnknown : Message
    }
}
