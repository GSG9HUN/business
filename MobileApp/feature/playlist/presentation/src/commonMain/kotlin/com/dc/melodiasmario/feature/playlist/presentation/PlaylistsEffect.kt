package com.dc.melodiasmario.feature.playlist.presentation

import com.dc.melodiasmario.core.presentation.MviEffect

/** One-time Playlists outcomes separated by navigation, feedback and UI responsibility. */
sealed interface PlaylistsEffect : MviEffect {

    /** Destination changes handled exclusively by the Route. */
    sealed interface Navigation : PlaylistsEffect {

        /**
         * Describes the navigate to guild selector variant of [PlaylistsEffect].
         */
        data object GuildSelector : Navigation

        /**
         * Describes the navigate to playlist tracks variant of [PlaylistsEffect].
         *
         * @property playlistId Identifier of the saved playlist.
         */
        data class PlaylistTracks(val playlistId: String) : Navigation
    }

    /** User feedback mapped independently from navigation. */
    sealed interface Message : PlaylistsEffect {

        /**
         * Describes the artwork saved variant of [PlaylistsEffect].
         */
        data object ArtworkSaved : Message

        /**
         * Describes the artwork save failed variant of [PlaylistsEffect].
         */
        data object ArtworkSaveFailed : Message

        /**
         * Describes the playlist created variant of [PlaylistsEffect].
         */
        data object PlaylistCreated : Message

        /**
         * Describes the playlist create failed variant of [PlaylistsEffect].
         */
        data object PlaylistCreateFailed : Message

        /**
         * Describes the playlist renamed variant of [PlaylistsEffect].
         */
        data object PlaylistRenamed : Message

        /**
         * Describes the playlist rename failed variant of [PlaylistsEffect].
         */
        data object PlaylistRenameFailed : Message

        /**
         * Describes the playlist deleted variant of [PlaylistsEffect].
         */
        data object PlaylistDeleted : Message

        /**
         * Describes the playlist delete failed variant of [PlaylistsEffect].
         */
        data object PlaylistDeleteFailed : Message
    }
}
