package com.dc.melodiasmario.feature.login.presentation

import com.dc.melodiasmario.core.presentation.MviEffect

/** One-time Login outcomes separated by navigation, feedback and UI responsibility. */
sealed interface LoginEffect : MviEffect {

    /** Destination changes handled exclusively by the Route. */
    sealed interface Navigation : LoginEffect {

        /**
         * Describes the navigate to guild selector variant of [LoginEffect].
         */
        data object GuildSelector : Navigation

        /**
         * Describes the open external url variant of [LoginEffect].
         *
         * @property url Url.
         */
        data class ExternalUrl(val url: String) : Navigation
    }

    /** User feedback mapped independently from navigation. */
    sealed interface Message : LoginEffect {

        /**
         * Describes the show error variant of [LoginEffect].
         *
         * @property error Error.
         */
        data class ShowError(val error: String) : Message
    }
}
