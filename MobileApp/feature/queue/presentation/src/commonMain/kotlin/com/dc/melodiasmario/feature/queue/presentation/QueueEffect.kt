package com.dc.melodiasmario.feature.queue.presentation

import com.dc.melodiasmario.core.presentation.MviEffect

/** One-time Queue outcomes separated by navigation, feedback and UI responsibility. */
sealed interface QueueEffect : MviEffect {

    /** Destination changes handled exclusively by the Route. */
    sealed interface Navigation : QueueEffect {

        /**
         * Describes the navigate to guild selector variant of [QueueEffect].
         */
        data object GuildSelector : Navigation
    }

    /** User feedback mapped independently from navigation. */
    sealed interface Message : QueueEffect {

        /**
         * Describes the search failed variant of [QueueEffect].
         */
        data object SearchFailed : Message

        /**
         * Describes the bot command accepted variant of [QueueEffect].
         */
        data object BotCommandAccepted : Message

        /**
         * Describes the bot command succeeded variant of [QueueEffect].
         *
         * @property commandType Command type.
         */
        data class BotCommandSucceeded(
            val commandType: String
        ) : Message

        /**
         * Describes the bot command failed variant of [QueueEffect].
         *
         * @property commandType Command type.
         * @property errorKey Error key.
         */
        data class BotCommandFailed(
            val commandType: String,
            val errorKey: String?
        ) : Message

        /**
         * Describes the bot command timed out variant of [QueueEffect].
         */
        data object BotCommandTimedOut : Message

        /**
         * Describes the add to queue failed variant of [QueueEffect].
         */
        data object AddToQueueFailed : Message

        /**
         * Describes the remove from queue failed variant of [QueueEffect].
         */
        data object RemoveFromQueueFailed : Message

        /**
         * Describes the clear queue failed variant of [QueueEffect].
         */
        data object ClearQueueFailed : Message

        /**
         * Describes the shuffle queue failed variant of [QueueEffect].
         */
        data object ShuffleQueueFailed : Message

        /**
         * Describes the move track failed variant of [QueueEffect].
         */
        data object MoveTrackFailed : Message

        /**
         * Describes the playlist save failed variant of [QueueEffect].
         *
         * @property detail Detail.
         */
        data class PlaylistSaveFailed(
            val detail: String?
        ) : Message
    }
}
