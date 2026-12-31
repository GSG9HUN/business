package com.dc.melodiasmario.core.presentation.feedback

import com.dc.melodiasmario.core.common.OperationContext
import com.dc.melodiasmario.core.model.realtime.RealtimeNotice
import com.dc.melodiasmario.core.presentation.MviEffect
import kotlinx.coroutines.CompletableDeferred
import kotlinx.coroutines.currentCoroutineContext
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.withContext

/**
 * Tracks only locally started operations. An early notice waits for its own outcome while other
 * notices continue. Unmatched, evicted, failed and cancelled operations never hide an event.
 */
object OperationFeedback {
    private const val MAX_OPERATIONS = 256
    private val outcomes = MutableStateFlow<Map<String, CompletableDeferred<FeedbackOperation?>>>(value = emptyMap())

    /** Starts a separate operation before collecting the cold request flow. */
    suspend fun <T> track(enabled: Boolean = true, action: suspend () -> T): T {
        if (!enabled) {
            return action()
        }

        val context = OperationContext()
        val outcome = CompletableDeferred<FeedbackOperation?>()

        outcomes.update { previous ->
            val retained = if (previous.size < MAX_OPERATIONS) previous else previous - previous.keys.first()
            retained + (context.operationId to outcome)
        }

        try {
            return withContext(context = context) { action() }
        } finally {
            if (outcome.complete(value = null)) {
                outcomes.update { pending -> pending - context.operationId }
            }
        }
    }

    /** Records a successful local message after it has been dispatched. */
    suspend fun reported(operation: FeedbackOperation) {
        val operationId = currentCoroutineContext()[OperationContext]?.operationId ?: return
        outcomes.value[operationId]?.complete(value = operation)
    }

    /** Consumes at most one equivalent business notice for a successful local operation. */
    suspend fun consume(notice: RealtimeNotice): Boolean {
        val operationId = notice.originOperationId ?: return false
        val outcome = outcomes.value[operationId] ?: return false
        val operation = outcome.await() ?: return false

        if (notice.eventName !in operation.events) {
            return false
        }

        while (true) {
            val current = outcomes.value

            if (current[operationId] !== outcome) {
                return false
            }

            if (outcomes.compareAndSet(expect = current, update = current - operationId)) {
                return true
            }
        }
    }
}


