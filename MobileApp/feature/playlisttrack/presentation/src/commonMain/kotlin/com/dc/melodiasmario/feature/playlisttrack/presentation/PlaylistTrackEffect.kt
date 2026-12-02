package com.dc.melodiasmario.feature.playlisttrack.presentation

import com.dc.melodiasmario.core.presentation.MviEffect

/** One-time PlaylistTrack outcomes separated by navigation, feedback and UI responsibility. */
sealed interface PlaylistTrackEffect : MviEffect {

    /** Destination changes handled exclusively by the Route. */
    sealed interface Navigation : PlaylistTrackEffect {

        /**
         * Describes the navigate back variant of [PlaylistTrackEffect].
         */
        data object Back : Navigation
    }

    /** User feedback mapped independently from navigation. */
    sealed interface Message : PlaylistTrackEffect {

        /**
         * Describes the operation failed variant of [PlaylistTrackEffect].
         */
        data object OperationFailed : Message

        /**
         * Describes the search failed variant of [PlaylistTrackEffect].
         */
        data object SearchFailed : Message

        /**
         * Describes the command accepted variant of [PlaylistTrackEffect].
         */
        data object CommandAccepted : Message

        /**
         * Describes the track added variant of [PlaylistTrackEffect].
         */
        data object TrackAdded : Message

        /**
         * Describes the playlist loaded variant of [PlaylistTrackEffect].
         */
        data object PlaylistLoaded : Message

        /**
         * Describes the track removed variant of [PlaylistTrackEffect].
         */
        data object TrackRemoved : Message

        /**
         * Describes the order updated variant of [PlaylistTrackEffect].
         */
        data object OrderUpdated : Message

        /**
         * Describes the command timed out variant of [PlaylistTrackEffect].
         */
        data object CommandTimedOut : Message
    }
}
