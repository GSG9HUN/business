package com.dc.melodiasmario.feature.queue.ui.components

import androidx.compose.runtime.Composable
import com.dc.melodiasmario.core.commonui.feedback.model.MToastData
import com.dc.melodiasmario.core.commonui.feedback.model.MToastType
import com.dc.melodiasmario.core.presentation.feedback.FeedbackOperation
import com.dc.melodiasmario.feature.queue.generated.resources.Res
import com.dc.melodiasmario.feature.queue.generated.resources.queue_command_failed
import com.dc.melodiasmario.feature.queue.generated.resources.queue_playlist_save_failed
import com.dc.melodiasmario.feature.queue.generated.resources.queue_search_failed
import com.dc.melodiasmario.feature.queue.presentation.QueueEffect
import org.jetbrains.compose.resources.stringResource

/**
 * Provides queue effect messages for the components layer.
 */
internal data class QueueEffectMessages(
    private val commands: QueueCommandMessages,
    private val operationFailed: String,
    private val searchFailed: String,
    private val playlistSaveFailed: String
) {
    /**
     * Maps the supplied effect to localized toast data for a feedback effect.
     */
    fun toastDataFor(effect: QueueEffect.Message): MToastData {
        return when (effect) {

            QueueEffect.Message.BotCommandAccepted -> info(message = commands.accepted)

            is QueueEffect.Message.BotCommandSucceeded -> success(
                message = commands.successMessageFor(commandType = effect.commandType),
                operation = FeedbackOperation.fromCommand(commandType = effect.commandType)
            )

            is QueueEffect.Message.BotCommandFailed -> error(message = commands.errorMessageFor(errorKey = effect.errorKey))

            QueueEffect.Message.BotCommandTimedOut -> warning(
                message = commands.timedOut,
                durationMillis = 7_000
            )

            QueueEffect.Message.SearchFailed -> error(message = searchFailed)

            QueueEffect.Message.AddToQueueFailed,
            QueueEffect.Message.RemoveFromQueueFailed,
            QueueEffect.Message.ClearQueueFailed,
            QueueEffect.Message.ShuffleQueueFailed,
            QueueEffect.Message.MoveTrackFailed -> error(message = operationFailed)

            is QueueEffect.Message.PlaylistSaveFailed -> error(
                message = listOfNotNull(
                    playlistSaveFailed,
                    effect.detail?.takeIf { textValue -> textValue.isNotBlank() }
                )
                    .joinToString(separator = "\n"),
                durationMillis = 10_000
            )
        }
    }

    private fun info(message: String): MToastData = MToastData(message = message, type = MToastType.Info)

    private fun success(message: String, operation: FeedbackOperation?): MToastData = MToastData(
        message = message,
        type = MToastType.Success,
        operation = operation
    )

    private fun error(message: String): MToastData = MToastData(message = message, type = MToastType.Error)

    private fun error(message: String, durationMillis: Long): MToastData = MToastData(
        message = message,
        type = MToastType.Error,
        durationMillis = durationMillis
    )

    private fun warning(message: String, durationMillis: Long): MToastData = MToastData(
        message = message,
        type = MToastType.Warning,
        durationMillis = durationMillis
    )
}

/**
 * Provides queue effect messages for the current composition.
 */
@Composable
internal fun queueEffectMessages(): QueueEffectMessages = QueueEffectMessages(
    commands = queueCommandMessages(),
    operationFailed = stringResource(resource = Res.string.queue_command_failed),
    searchFailed = stringResource(resource = Res.string.queue_search_failed),
    playlistSaveFailed = stringResource(resource = Res.string.queue_playlist_save_failed)
)
