package com.dc.melodiasmario.core.realtime.session

import com.dc.melodiasmario.core.model.realtime.AudioEffectsRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
import com.dc.melodiasmario.core.realtime.playback.PlaybackDeltaReducer
import kotlin.time.Duration
import kotlin.time.Duration.Companion.milliseconds
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.currentCoroutineContext
import kotlinx.coroutines.delay
import kotlinx.coroutines.ensureActive
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.catch
import kotlinx.coroutines.flow.emitAll
import kotlinx.coroutines.flow.filter
import kotlinx.coroutines.flow.flow
import kotlinx.coroutines.flow.mapNotNull
import kotlinx.coroutines.flow.onEach
import kotlinx.coroutines.isActive

/**
 * Owns one subscription registry and reconnect loop for the lifetime of the repository.
 * The transport follows the live topic set during each authenticated attempt.
 * Invalidate outstanding effect reads once per accepted event before notifying the screen collectors.
 */
class RealtimeSession(
    scope: CoroutineScope,
    private val generation: StateFlow<Long>,
    private val open: (
        guildId: String?,
        topics: StateFlow<Set<RealtimeTopic>>,
        expectedGeneration: Long
    ) -> Flow<MobileRealtimeEvent>,
    private val invalidateAudioEffects: suspend (guildId: String) -> Unit,
    stop: suspend () -> Unit
) {
    private val subscriptions = RealtimeSubscriptions(
        scope = scope,
        generation = generation,
        connect = ::observeWithReconnect,
        stop = stop
    )

    /** Each collector registers only its own topics and releases them on cancellation. */
    fun events(guildId: String?, topics: Set<RealtimeTopic>): Flow<MobileRealtimeEvent> {
        return subscriptions.events(guildId = guildId, topics = topics)
    }

    /** Closes subscriptions and the underlying transport, including pending retries. */
    suspend fun disconnect() {
        subscriptions.disconnect()
    }

    private fun observeWithReconnect(target: RealtimeTarget, topics: StateFlow<Set<RealtimeTopic>>): Flow<MobileRealtimeEvent> = flow {
        val expected = target.generation
        var attempt = 0

        while (currentCoroutineContext().isActive && isCurrentSession(expected = expected)) {
            observeAuthorizedEvents(target = target, topics = topics)
                .catch { error ->
                    if (error is CancellationException || error !is Exception) {
                        throw error
                    }

                    currentCoroutineContext().ensureActive()
                }.collect { event ->
                    attempt = 0

                    if (isCurrentSession(expected = expected)) {
                        emit(value = event)
                    }
                }

            if (!isCurrentSession(expected = expected)) {
                break
            }

            delay(duration = reconnectDelay(attempt = attempt))
            attempt = (attempt + 1).coerceAtMost(MAX_STEP)
        }
    }

    private fun observeAuthorizedEvents(target: RealtimeTarget, topics: StateFlow<Set<RealtimeTopic>>): Flow<MobileRealtimeEvent> = flow {
        val revisions = RealtimeRevisions()
        val playbackDeltaReducer = PlaybackDeltaReducer()

        val events = open(target.guildId, topics, target.generation)

        val accepted = events.filter { event ->
            revisions.accept(event = event)
        }
            .mapNotNull { event -> playbackDeltaReducer.reduce(event = event) }
            .onEach { event ->
                if (event is AudioEffectsRealtimeEvent && event.guildId == target.guildId) {
                    invalidateAudioEffects(event.guildId)
                }
            }

        emitAll(flow = accepted)
    }

    /**
     * Calculates the reconnect delay using exponential backoff.
     * The left bit shift (1 shl attempt) is equivalent to 2^attempt,
     * doubling the initial delay with each consecutive retry.
     */
    private fun reconnectDelay(attempt: Int): Duration = INITIAL_DELAY_MILLIS.milliseconds * (1 shl attempt)

    private fun isCurrentSession(expected: Long): Boolean = expected == generation.value

    private companion object {
        const val INITIAL_DELAY_MILLIS = 1_000L
        const val MAX_STEP = 4
    }
}
