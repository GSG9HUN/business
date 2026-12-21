package com.dc.melodiasmario.core.data.realtime

import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEvent
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Job
import kotlinx.coroutines.cancelAndJoin
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asSharedFlow
import kotlinx.coroutines.launch

/**
 * Owns the active realtime connection and its event stream.
 */
internal class RealtimeConnectionManager(
    private val scope: CoroutineScope,
    private val generation: StateFlow<Long>,
    private val connect: (guildId: String?, generation: Long) -> Flow<MobileRealtimeEvent>,
    private val stop: suspend () -> Unit
) {

    private val _events = MutableSharedFlow<Pair<RealtimeTarget, MobileRealtimeEvent>>()

    val events = _events.asSharedFlow()

    private var activeTarget: RealtimeTarget? = null

    private var connectionJob: Job? = null

    suspend fun updateConnection(target: RealtimeTarget?) {
        if (target == activeTarget && (target == null || connectionJob?.isActive == true)) {
            return
        }

        disconnect()

        target?.let { nextTarget -> startConnection(target = nextTarget) }
    }

    suspend fun disconnect() {
        connectionJob?.cancelAndJoin()

        connectionJob = null

        if (activeTarget != null) {
            activeTarget = null
            stop()
        }
    }

    private fun startConnection(target: RealtimeTarget) {
        activeTarget = target

        connectionJob = scope.launch {
            connect(target.guildId, target.generation).collect { event ->
                publishEvent(target = target, event = event)
            }
        }
    }

    private suspend fun publishEvent(target: RealtimeTarget, event: MobileRealtimeEvent) {
        if (target.generation != generation.value) {
            return
        }

        _events.emit(value = target to event)
    }
}
