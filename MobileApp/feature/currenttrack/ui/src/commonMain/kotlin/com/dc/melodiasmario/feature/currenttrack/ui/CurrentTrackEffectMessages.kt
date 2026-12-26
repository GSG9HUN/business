package com.dc.melodiasmario.feature.currenttrack.ui

import androidx.compose.runtime.Composable
import com.dc.melodiasmario.core.commonui.feedback.model.MToastData
import com.dc.melodiasmario.core.commonui.feedback.model.MToastType
import com.dc.melodiasmario.core.commonui.feedback.model.ToastOperation
import com.dc.melodiasmario.feature.currenttrack.generated.resources.Res
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_add_to_queue_failed
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_added_to_queue
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_clear_queue_failed
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_cleared_queue
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_favorite_failed
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_favorite_removed
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_favorite_saved
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_load_failed
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_move_to_index_failed
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_next_track_failed
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_play_pause_toggle_failed
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_playback_updated
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_previous_track_failed
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_queue_shuffled
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_remove_from_queue_failed
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_removed_from_queue
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_repeat_mode_change_failed
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_repeat_mode_changed
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_search_failed
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_seek_failed
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_seek_succeeded
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_seek_unknown
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_shuffle_queue_failed
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_volume_failed
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_volume_succeeded
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_volume_unknown
import com.dc.melodiasmario.feature.currenttrack.presentation.CurrentTrackEffect
import org.jetbrains.compose.resources.stringResource

/**
 * Provides current track effect messages for the ui layer.
 */
internal data class CurrentTrackEffectMessages(
    private val commandMessages: CurrentTrackCommandMessages,
    private val favoriteSaved: String,
    private val favoriteRemoved: String,
    private val favoriteFailed: String,
    private val addedToQueue: String,
    private val removedFromQueue: String,
    private val clearedQueue: String,
    private val repeatModeChanged: String,
    private val queueShuffled: String,
    private val playbackUpdated: String,
    private val loadFailed: String,
    private val searchFailed: String,
    private val addToQueueFailed: String,
    private val removeFromQueueFailed: String,
    private val clearQueueFailed: String,
    private val nextTrackFailed: String,
    private val previousTrackFailed: String,
    private val repeatModeChangeFailed: String,
    private val shuffleQueueFailed: String,
    private val playPauseToggleFailed: String,
    private val volumeSucceeded: String,
    private val volumeFailed: String,
    private val volumeUnknown: String,
    private val seekSucceeded: String,
    private val seekFailed: String,
    private val seekUnknown: String,
    private val moveToIndexFailed: String
) {
    /**
     * Maps the supplied effect to localized toast data for a feedback effect.
     */
    fun toastDataFor(effect: CurrentTrackEffect.Message): MToastData = when (effect) {
        CurrentTrackEffect.Message.FavoriteSaved -> success(message = favoriteSaved, operation = ToastOperation.Favorites)
        CurrentTrackEffect.Message.FavoriteRemoved -> success(message = favoriteRemoved, operation = ToastOperation.Favorites)
        CurrentTrackEffect.Message.FavoriteFailed -> error(message = favoriteFailed)
        CurrentTrackEffect.Message.VolumeSucceeded -> success(message = volumeSucceeded, operation = ToastOperation.Volume)
        CurrentTrackEffect.Message.VolumeFailed -> error(message = volumeFailed)
        CurrentTrackEffect.Message.VolumeOutcomeUnknown -> info(message = volumeUnknown)

        CurrentTrackEffect.Message.BotCommandAccepted -> info(message = commandMessages.accepted)

        is CurrentTrackEffect.Message.BotCommandSucceeded -> success(
            message = commandMessages.successMessageFor(commandType = effect.commandType),
            operation = ToastOperation.fromCommand(commandType = effect.commandType)
        )

        is CurrentTrackEffect.Message.BotCommandFailed -> error(
            message = commandMessages.errorMessageFor(commandType = effect.commandType, errorKey = effect.errorKey)
        )

        CurrentTrackEffect.Message.SeekSucceeded -> success(message = seekSucceeded, operation = ToastOperation.Seek)
        CurrentTrackEffect.Message.SeekFailed -> error(message = seekFailed)
        CurrentTrackEffect.Message.SeekOutcomeUnknown -> info(message = seekUnknown)
        CurrentTrackEffect.Message.AddedToQueue -> success(message = addedToQueue, operation = ToastOperation.Add)
        CurrentTrackEffect.Message.RemovedFromQueue -> success(message = removedFromQueue, operation = ToastOperation.Remove)
        CurrentTrackEffect.Message.ClearedQueue -> success(message = clearedQueue, operation = ToastOperation.Clear)
        CurrentTrackEffect.Message.RepeatModeChanged -> success(message = repeatModeChanged, operation = ToastOperation.Repeat)
        CurrentTrackEffect.Message.QueueShuffled -> success(message = queueShuffled, operation = ToastOperation.Shuffle)
        CurrentTrackEffect.Message.PlayPauseToggled -> success(message = playbackUpdated, operation = ToastOperation.Toggle)
        CurrentTrackEffect.Message.MoveToIndexFailed -> error(message = moveToIndexFailed)
        CurrentTrackEffect.Message.LoadCurrentTrackFailed -> error(message = loadFailed)
        CurrentTrackEffect.Message.SearchFailed -> error(message = searchFailed)
        CurrentTrackEffect.Message.AddToQueueFailed -> error(message = addToQueueFailed)
        CurrentTrackEffect.Message.RemoveFromQueueFailed -> error(message = removeFromQueueFailed)
        CurrentTrackEffect.Message.ClearQueueFailed -> error(message = clearQueueFailed)
        CurrentTrackEffect.Message.NextTrackFailed -> error(message = nextTrackFailed)
        CurrentTrackEffect.Message.PreviousTrackFailed -> error(message = previousTrackFailed)
        CurrentTrackEffect.Message.RepeatModeChangeFailed -> error(message = repeatModeChangeFailed)
        CurrentTrackEffect.Message.ShuffleQueueFailed -> error(message = shuffleQueueFailed)
        CurrentTrackEffect.Message.PlayPauseToggleFailed -> error(message = playPauseToggleFailed)
    }

    private fun success(message: String, operation: ToastOperation?): MToastData = MToastData(
        message = message,
        type = MToastType.Success,
        operation = operation
    )
    private fun error(message: String): MToastData = MToastData(message = message, type = MToastType.Error)
    private fun info(message: String): MToastData = MToastData(message = message, type = MToastType.Info)
}

/**
 * Provides current track effect messages for the current composition.
 */
@Composable
internal fun currentTrackEffectMessages(): CurrentTrackEffectMessages = CurrentTrackEffectMessages(
    favoriteSaved = stringResource(resource = Res.string.currenttrack_favorite_saved),
    favoriteRemoved = stringResource(resource = Res.string.currenttrack_favorite_removed),
    favoriteFailed = stringResource(resource = Res.string.currenttrack_favorite_failed),
    commandMessages = currentTrackCommandMessages(),
    addedToQueue = stringResource(resource = Res.string.currenttrack_added_to_queue),
    removedFromQueue = stringResource(resource = Res.string.currenttrack_removed_from_queue),
    clearedQueue = stringResource(resource = Res.string.currenttrack_cleared_queue),
    repeatModeChanged = stringResource(resource = Res.string.currenttrack_repeat_mode_changed),
    queueShuffled = stringResource(resource = Res.string.currenttrack_queue_shuffled),
    playbackUpdated = stringResource(resource = Res.string.currenttrack_playback_updated),
    loadFailed = stringResource(resource = Res.string.currenttrack_load_failed),
    searchFailed = stringResource(resource = Res.string.currenttrack_search_failed),
    addToQueueFailed = stringResource(resource = Res.string.currenttrack_add_to_queue_failed),
    removeFromQueueFailed = stringResource(resource = Res.string.currenttrack_remove_from_queue_failed),
    clearQueueFailed = stringResource(resource = Res.string.currenttrack_clear_queue_failed),
    nextTrackFailed = stringResource(resource = Res.string.currenttrack_next_track_failed),
    previousTrackFailed = stringResource(resource = Res.string.currenttrack_previous_track_failed),
    repeatModeChangeFailed = stringResource(resource = Res.string.currenttrack_repeat_mode_change_failed),
    shuffleQueueFailed = stringResource(resource = Res.string.currenttrack_shuffle_queue_failed),
    playPauseToggleFailed = stringResource(resource = Res.string.currenttrack_play_pause_toggle_failed),
    volumeSucceeded = stringResource(resource = Res.string.currenttrack_volume_succeeded),
    volumeFailed = stringResource(resource = Res.string.currenttrack_volume_failed),
    volumeUnknown = stringResource(resource = Res.string.currenttrack_volume_unknown),
    seekSucceeded = stringResource(resource = Res.string.currenttrack_seek_succeeded),
    seekFailed = stringResource(resource = Res.string.currenttrack_seek_failed),
    seekUnknown = stringResource(resource = Res.string.currenttrack_seek_unknown),
    moveToIndexFailed = stringResource(resource = Res.string.currenttrack_move_to_index_failed)
)
