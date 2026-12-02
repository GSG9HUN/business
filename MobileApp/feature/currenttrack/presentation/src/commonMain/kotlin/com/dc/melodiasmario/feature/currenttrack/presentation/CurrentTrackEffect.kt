package com.dc.melodiasmario.feature.currenttrack.presentation

import com.dc.melodiasmario.core.presentation.MviEffect

/**
 * Defines one-time current track presentation outcomes.
 */
sealed interface CurrentTrackEffect : MviEffect {

    /** The server confirmed saving the source as a personal favorite. */
    data object FavoriteSaved : CurrentTrackEffect

    /** The server confirmed removing the personal favorite. */
    data object FavoriteRemoved : CurrentTrackEffect

    /** A favorite mutation failed or its outcome requires a fresh status lookup. */
    data object FavoriteFailed : CurrentTrackEffect

    /** Opens discovery in the captured guild context. */
    data class NavigateToDiscovery(val guildId: String) : CurrentTrackEffect

    /**
     * Navigates to the separate audio-effect feature for the currently selected guild.
     *
     * @property guildId Guild captured when the navigation request was handled.
     */
    data class NavigateToAudioEffect(val guildId: String) : CurrentTrackEffect

    /** The server confirmed the requested volume. */
    data object VolumeSucceeded : CurrentTrackEffect

    /** The volume request was rejected or failed. */
    data object VolumeFailed : CurrentTrackEffect

    /** Audio completion is unknown; refresh confirmed state before submitting again. */
    data object VolumeOutcomeUnknown : CurrentTrackEffect

    /** The server confirmed the seek completed for the captured playback attempt. */
    data object SeekSucceeded : CurrentTrackEffect

    /** The seek was rejected or failed; refresh before submitting another gesture. */
    data object SeekFailed : CurrentTrackEffect

    /** Terminal seek completion was not observed; this is not proof of rollback. */
    data object SeekOutcomeUnknown : CurrentTrackEffect

    /**
     * Describes the navigate to guild selector variant of [CurrentTrackEffect].
     */
    data object NavigateToGuildSelector : CurrentTrackEffect

    /**
     * Describes the navigate to profile variant of [CurrentTrackEffect].
     */
    data object NavigateToProfile : CurrentTrackEffect

    /**
     * Describes the load current track failed variant of [CurrentTrackEffect].
     */
    data object LoadCurrentTrackFailed : CurrentTrackEffect

    /**
     * Describes the search failed variant of [CurrentTrackEffect].
     */
    data object SearchFailed : CurrentTrackEffect

    /**
     * Describes the bot command accepted variant of [CurrentTrackEffect].
     */
    data object BotCommandAccepted : CurrentTrackEffect

    /**
     * Describes the bot command succeeded variant of [CurrentTrackEffect].
     *
     * @property commandType Command type.
     */
    data class BotCommandSucceeded(val commandType: String) : CurrentTrackEffect

    /**
     * Describes the bot command failed variant of [CurrentTrackEffect].
     *
     * @property commandType Command type.
     * @property errorKey Error key.
     */
    data class BotCommandFailed(val commandType: String, val errorKey: String?) : CurrentTrackEffect

    /**
     * Describes the added to queue variant of [CurrentTrackEffect].
     */
    data object AddedToQueue : CurrentTrackEffect

    /**
     * Describes the add to queue failed variant of [CurrentTrackEffect].
     */
    data object AddToQueueFailed : CurrentTrackEffect

    /**
     * Describes the removed from queue variant of [CurrentTrackEffect].
     */
    data object RemovedFromQueue : CurrentTrackEffect

    /**
     * Describes the remove from queue failed variant of [CurrentTrackEffect].
     */
    data object RemoveFromQueueFailed : CurrentTrackEffect

    /**
     * Describes the cleared queue variant of [CurrentTrackEffect].
     */
    data object ClearedQueue : CurrentTrackEffect

    /**
     * Describes the clear queue failed variant of [CurrentTrackEffect].
     */
    data object ClearQueueFailed : CurrentTrackEffect

    /**
     * Describes the next track failed variant of [CurrentTrackEffect].
     */
    data object NextTrackFailed : CurrentTrackEffect

    /**
     * Describes the previous track failed variant of [CurrentTrackEffect].
     */
    data object PreviousTrackFailed : CurrentTrackEffect

    /**
     * Describes the repeat mode changed variant of [CurrentTrackEffect].
     */
    data object RepeatModeChanged : CurrentTrackEffect

    /**
     * Describes the repeat mode change failed variant of [CurrentTrackEffect].
     */
    data object RepeatModeChangeFailed : CurrentTrackEffect

    /**
     * Describes the queue shuffled variant of [CurrentTrackEffect].
     */
    data object QueueShuffled : CurrentTrackEffect

    /**
     * Describes the shuffle queue failed variant of [CurrentTrackEffect].
     */
    data object ShuffleQueueFailed : CurrentTrackEffect

    /**
     * Describes the play pause toggled variant of [CurrentTrackEffect].
     */
    data object PlayPauseToggled : CurrentTrackEffect

    /**
     * Describes the play pause toggle failed variant of [CurrentTrackEffect].
     */
    data object PlayPauseToggleFailed : CurrentTrackEffect

    /**
     * Describes the move to index failed variant of [CurrentTrackEffect].
     */
    data object MoveToIndexFailed : CurrentTrackEffect
}
