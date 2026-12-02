package com.dc.melodiasmario.feature.profile.presentation

import com.dc.melodiasmario.core.presentation.MviEffect

/** One-time Profile outcomes separated by navigation, feedback and UI responsibility. */
sealed interface ProfileEffect : MviEffect {

    /** Destination changes handled exclusively by the Route. */
    sealed interface Navigation : ProfileEffect {

        /**
         * Describes the navigate back variant of [ProfileEffect].
         */
        data object Back : Navigation

        /**
         * Describes the navigate to login variant of [ProfileEffect].
         */
        data object Login : Navigation
    }

    /** User feedback mapped independently from navigation. */
    sealed interface Message : ProfileEffect {

        /**
         * Describes the settings saved variant of [ProfileEffect].
         */
        data object SettingsSaved : Message

        /**
         * Describes the settings saved failed variant of [ProfileEffect].
         */
        data object SettingsSavedFailed : Message

        /**
         * Describes the logout success variant of [ProfileEffect].
         */
        data object LogoutSuccess : Message

        /**
         * Describes the logout failed variant of [ProfileEffect].
         */
        data object LogoutFailed : Message
    }

    /** Local UI and platform actions that do not represent user feedback. */
    sealed interface Action : ProfileEffect {

        /**
         * Describes the open language selector variant of [ProfileEffect].
         */
        data object OpenLanguageSelector : Action

        /**
         * Describes the open appearance selector variant of [ProfileEffect].
         */
        data object OpenAppearanceSelector : Action

        /**
         * Describes the change biometric lock variant of [ProfileEffect].
         *
         * @property enabled Whether the control accepts interaction.
         */
        data class ChangeBiometricLock(val enabled: Boolean) : Action
    }
}
