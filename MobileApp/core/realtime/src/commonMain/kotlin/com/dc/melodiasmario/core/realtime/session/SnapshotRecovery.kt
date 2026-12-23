package com.dc.melodiasmario.core.realtime.session

import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.CoroutineStart
import kotlinx.coroutines.Job
import kotlinx.coroutines.cancelAndJoin
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.flow.updateAndGet
import kotlinx.coroutines.isActive
import kotlinx.coroutines.launch

/**
 * Coordinates snapshot recovery independently for each stream
 * within a single authenticated realtime connection.
 */
internal class SnapshotRecovery(private val scope: CoroutineScope) {
    private val jobs = mutableMapOf<RealtimeTopic, Job>()

    private val sequence = MutableStateFlow(value = 0L)

    private val pending = MutableStateFlow(value = emptyMap<RealtimeTopic, Long>())

    /** Exposes outstanding snapshot requests and their identifiers. */
    val requests: StateFlow<Map<RealtimeTopic, Long>> = pending.asStateFlow()

    /**
     * Starts recovery for the requested topic unless it is
     * already waiting for an authoritative snapshot.
     */
    fun request(topic: RealtimeTopic) {
        if (topic in jobs) {
            return
        }

        jobs[topic] = scope.launch(start = CoroutineStart.UNDISPATCHED) {
            while (isActive) {
                val requestId = sequence.updateAndGet { current -> current + 1L }

                pending.update { requests -> requests + (topic to requestId) }

                delay(timeMillis = RETRY_MILLIS)
            }
        }
    }

    /** Stops recovery after the requested baseline has been accepted. */
    suspend fun resolve(topic: RealtimeTopic) {
        val job = jobs.remove(key = topic) ?: return

        job.cancelAndJoin()

        pending.update { requests -> requests - topic }
    }

    /** Cancels outstanding recovery attempts when the connection ends. */
    fun close() {
        jobs.values.forEach { job -> job.cancel() }
    }

    private companion object {
        const val RETRY_MILLIS = 30_000L
    }
}
