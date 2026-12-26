package com.dc.melodiasmario.core.commonui.feedback.state

import com.dc.melodiasmario.core.commonui.feedback.model.MToastData
import kotlin.time.Duration.Companion.seconds
import kotlin.time.TimeMark
import kotlin.time.TimeSource
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.flow

private val pairingWindow = 3.seconds

private data class PendingToast(val toast: MToastData, val received: TimeMark)

/**
 * Pair one local success with one matching realtime event, in either order.
 * State belongs to the foreground guild collector. Two remote changes always remain distinct.
 */
internal fun Flow<MToastData>.pairConfirmations(): Flow<MToastData> = flow {
    val pending = mutableListOf<PendingToast>()
    collect { toast ->
        if (toast.operation == null && toast.eventName == null) {
            emit(toast)
            return@collect
        }

        pending.removeAll { it.received.elapsedNow() >= pairingWindow }
        val index = pending.indexOfFirst { item -> item.toast.confirms(toast) || toast.confirms(item.toast) }

        if (index >= 0) {
            pending.removeAt(index)
        } else {
            pending.add(PendingToast(toast = toast, received = TimeSource.Monotonic.markNow()))
            emit(toast)
        }
    }
}

private fun MToastData.confirms(local: MToastData): Boolean {
    val name = eventName ?: return false
    val operation = local.operation ?: return false
    return name in operation.events
}
