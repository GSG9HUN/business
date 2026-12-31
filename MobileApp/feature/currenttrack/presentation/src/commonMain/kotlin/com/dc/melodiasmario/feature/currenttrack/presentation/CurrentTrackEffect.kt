package com.dc.melodiasmario.feature.currenttrack.presentation

import com.dc.melodiasmario.core.presentation.MviEffect

/** One-time CurrentTrack outcomes separated by navigation, feedback and UI responsibility. */
sealed interface CurrentTrackEffect : MviEffect {

    /** Destination changes handled exclusively by the Route. */
    sealed interface Navigation : CurrentTrackEffect {

        /** Opens guild music preferences using the captured guild identifier. */
        data class ServerSettings(val guildId: String) : Navigation

        /** Opens discovery in the captured guild context. */
        data class Discovery(
            val guildId: String,
            val favorites: Boolean = false
        ) : Navigation

        /**
         * Navigates to the separate audio-effect feature for the currently selected guild.
         *
         * @property guildId Guild captured when the navigation request was handled.
         */
        data class AudioEffect(val guildId: String) : Navigation

        /**
         * Describes the navigate to guild selector variant of [CurrentTrackEffect].
         */
        data object GuildSelector : Navigation

        /**
         * Describes the navigate to profile variant of [CurrentTrackEffect].
         */
        data object Profile : Navigation
    }

    /** User feedback mapped independently from navigation. */
    sealed interface Message : CurrentTrackEffect {

        /** The server confirmed saving the source as a personal favorite. */
        data object FavoriteSaved : Message

        /** The server confirmed removing the personal favorite. */
        data object FavoriteRemoved : Message

        /** A favorite mutation failed or its outcome requires a fresh status lookup. */
        data object FavoriteFailed : Message

        /** The server confirmed the requested volume. */
        data object VolumeSucceeded : Message

        /** The volume request was rejected or failed. */
        data object VolumeFailed : Message

        /** Audio completion is unknown; refresh confirmed state before submitting again. */
        data object VolumeOutcomeUnknown : Message

        /** The server confirmed the seek completed for the captured playback attempt. */
        data object SeekSucceeded : Message

        /** The seek was rejected or failed; refresh before submitting another gesture. */
        data object SeekFailed : Message

        /** Terminal seek completion was not observed; this is not proof of rollback. */
        data object SeekOutcomeUnknown : Message

        /**
         * Describes the load current track failed variant of [CurrentTrackEffect].
         */
        data object LoadCurrentTrackFailed : Message

        /**
         * Describes the search failed variant of [CurrentTrackEffect].
         */
        data object SearchFailed : Message

        /**
         * Describes the bot command accepted variant of [CurrentTrackEffect].
         */
        data object BotCommandAccepted : Message

        /**
         * Describes the bot command succeeded variant of [CurrentTrackEffect].
         *
         * @property commandType Command type.
         */
        data class BotCommandSucceeded(val commandType: String) : Message

        /**
         * Describes the bot command failed variant of [CurrentTrackEffect].
         *
         * @property commandType Command type.
         * @property errorKey Error key.
         */
        data class BotCommandFailed(val commandType: String, val errorKey: String?) : Message

        /**
         * Describes the added to queue variant of [CurrentTrackEffect].
         */
        data object AddedToQueue : Message

        /**
         * Describes the add to queue failed variant of [CurrentTrackEffect].
         */
        data object AddToQueueFailed : Message

        /**
         * Describes the removed from queue variant of [CurrentTrackEffect].
         */
        data object RemovedFromQueue : Message

        /**
         * Describes the remove from queue failed variant of [CurrentTrackEffect].
         */
        data object RemoveFromQueueFailed : Message

        /**
         * Describes the cleared queue variant of [CurrentTrackEffect].
         */
        data object ClearedQueue : Message

        /**
         * Describes the clear queue failed variant of [CurrentTrackEffect].
         */
        data object ClearQueueFailed : Message

        /**
         * Describes the next track failed variant of [CurrentTrackEffect].
         */
        data object NextTrackFailed : Message

        /**
         * Describes the previous track failed variant of [CurrentTrackEffect].
         */
        data object PreviousTrackFailed : Message

        /**
         * Describes the repeat mode changed variant of [CurrentTrackEffect].
         */
        data object RepeatModeChanged : Message

        /**
         * Describes the repeat mode change failed variant of [CurrentTrackEffect].
         */
        data object RepeatModeChangeFailed : Message

        /**
         * Describes the queue shuffled variant of [CurrentTrackEffect].
         */
        data object QueueShuffled : Message

        /**
         * Describes the shuffle queue failed variant of [CurrentTrackEffect].
         */
        data object ShuffleQueueFailed : Message

        /**
         * Describes the play pause toggled variant of [CurrentTrackEffect].
         */
        data object PlayPauseToggled : Message

        /**
         * Describes the play pause toggle failed variant of [CurrentTrackEffect].
         */
        data object PlayPauseToggleFailed : Message

        /**
         * Describes the move to index failed variant of [CurrentTrackEffect].
         */
        data object MoveToIndexFailed : Message
    }
}
