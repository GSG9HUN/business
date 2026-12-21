package com.dc.melodiasmario.core.data.realtime

import com.dc.melodiasmario.core.data.audioeffect.ConfirmedAudioEffectsReads
import com.dc.melodiasmario.core.data.auth.AuthSessionMemoryCache
import com.dc.melodiasmario.core.data.auth.AuthorizedSessionProvider
import com.dc.melodiasmario.core.domain.realtime.RealtimeRepository
import com.dc.melodiasmario.core.model.realtime.AudioEffectsRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
import com.dc.melodiasmario.core.model.realtime.UserRealtimeEvent
import com.dc.melodiasmario.core.network.realtime.MobileRealtimeClient
import kotlin.time.Duration
import kotlin.time.Duration.Companion.milliseconds
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.SupervisorJob
import kotlinx.coroutines.currentCoroutineContext
import kotlinx.coroutines.delay
import kotlinx.coroutines.ensureActive
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.catch
import kotlinx.coroutines.flow.emitAll
import kotlinx.coroutines.flow.filter
import kotlinx.coroutines.flow.filterIsInstance
import kotlinx.coroutines.flow.flow
import kotlinx.coroutines.flow.onEach
import kotlinx.coroutines.isActive
import org.koin.core.annotation.Single

/** Shares one authenticated connection across active guild and user topics. */
@Single(binds = [RealtimeRepository::class])
class RealtimeRepositoryImpl(
    private val authorizedSessionProvider: AuthorizedSessionProvider,
    private val mobileRealtimeClient: MobileRealtimeClient,
    private val confirmedReads: ConfirmedAudioEffectsReads,
    private val sessions: AuthSessionMemoryCache
) : RealtimeRepository {
    override val connectionState = mobileRealtimeClient.connectionState

    private val subscriptions = RealtimeSubscriptions(
        scope = CoroutineScope(context = SupervisorJob() + Dispatchers.Default),
        generation = sessions.generation,
        connect = ::observeWithReconnect,
        stop = mobileRealtimeClient::disconnect
    )

    override fun observeGuildRealtime(guildId: String, topics: Set<RealtimeTopic>): Flow<RealtimeEvent> =
        subscriptions.events(guildId = guildId, topics = topics)
            .filterIsInstance<RealtimeEvent>()
            .filter { event -> event.guildId == guildId }

    override fun observeUserRealtime(topic: RealtimeTopic): Flow<UserRealtimeEvent> =
        subscriptions.events(guildId = null, topics = setOf(topic)).filterIsInstance<UserRealtimeEvent>()

    override suspend fun disconnect() = subscriptions.disconnect()

    private fun observeWithReconnect(
        target: RealtimeTarget,
        topics: StateFlow<Set<RealtimeTopic>>
    ): Flow<MobileRealtimeEvent> = flow {
        val expected = target.generation
        var attempt = 0

        while (currentCoroutineContext().isActive && isCurrentSession(expected = expected)) {
            observeAuthorizedGuild(target = target, topics = topics)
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

    private fun observeAuthorizedGuild(
        target: RealtimeTarget,
        topics: StateFlow<Set<RealtimeTopic>>
    ): Flow<MobileRealtimeEvent> = flow {
        val token = authorizedSessionProvider.getValidSession()

        if (isCurrentSession(expected = target.generation)) {
            val revisions = RealtimeRevisions()
            val events = mobileRealtimeClient.observeGuild(accessToken = token, guildId = target.guildId, topics = topics)

            val accepted = events.filter { event -> revisions.accept(event = event) }
                .onEach { event ->
                    if (event is AudioEffectsRealtimeEvent && event.guildId == target.guildId) {
                        confirmedReads.invalidate(guildId = event.guildId)
                    }
                }

            emitAll(flow = accepted)
        }
    }

    /**
     * Calculates the reconnect delay using exponential backoff.
     * The left bit shift (1 shl attempt) is equivalent to 2^attempt,
     * doubling the initial delay with each consecutive retry.
     */
    private fun reconnectDelay(attempt: Int): Duration = INITIAL_DELAY_MILLIS.milliseconds * (1 shl attempt)

    private fun isCurrentSession(expected: Long): Boolean = expected == sessions.generation.value

    private companion object {
        const val INITIAL_DELAY_MILLIS = 1_000L
        const val MAX_STEP = 4
    }
}
