package com.dc.melodiasmario.core.presentation.feedback

import com.dc.melodiasmario.core.presentation.MviEffect
import kotlinx.coroutines.flow.MutableSharedFlow

/** Pairs a delivered feature message with its operation without putting transport IDs on effects. */
suspend fun <Effect : MviEffect> MutableSharedFlow<Effect>.emitSuccess(value: Effect, operation: FeedbackOperation?) {
    val observed = subscriptionCount.value > 0

    emit(value = value)

    if (observed && operation != null) {
        OperationFeedback.reported(operation = operation)
    }
}
