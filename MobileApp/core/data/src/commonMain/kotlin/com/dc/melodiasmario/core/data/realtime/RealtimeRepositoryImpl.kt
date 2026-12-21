package com.dc.melodiasmario.core.data.realtime

import com.dc.melodiasmario.core.data.auth.AuthSessionMemoryCache
import com.dc.melodiasmario.core.data.auth.AuthorizedSessionProvider
import com.dc.melodiasmario.core.domain.realtime.RealtimeRepository
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeEvent
import com.dc.melodiasmario.core.model.realtime.UserRealtimeEvent
import com.dc.melodiasmario.core.network.realtime.MobileRealtimeClient
import kotlinx.coroutines.*
import kotlinx.coroutines.flow.*
import org.koin.core.annotation.Single
import kotlin.time.Duration
import kotlin.time.Duration.Companion.milliseconds

@Single(binds = [RealtimeRepository::class])
class RealtimeRepositoryImpl(
    private val authorizedSessionProvider: AuthorizedSessionProvider,
    private val mobileRealtimeClient: MobileRealtimeClient,
    private val sessions: AuthSessionMemoryCache
) : RealtimeRepository {
    override val connectionState = mobileRealtimeClient.connectionState

    private val subscriptions = RealtimeSubscriptions(
        scope = CoroutineScope(SupervisorJob() + Dispatchers.Default),
        generation = sessions.generation,
        connect = ::observeWithReconnect,
        stop = mobileRealtimeClient::disconnect
    )

    override fun observeGuildRealtime(guildId: String): Flow<RealtimeEvent> =
        subscriptions.events(guildId = guildId)
            .filterIsInstance<RealtimeEvent>()
            .filter { it.guildId == guildId }

    override fun observeUserRealtime(): Flow<UserRealtimeEvent> =
        subscriptions.events(guildId = null).filterIsInstance<UserRealtimeEvent>()

    override suspend fun disconnect() = subscriptions.disconnect()

    private fun observeWithReconnect(guildId: String?, expected: Long): Flow<MobileRealtimeEvent> = flow {
        var attempt = 0

        while (currentCoroutineContext().isActive && isCurrentSession(expected)) {
            observeAuthorizedGuild(guildId = guildId, expected = expected)
                .catch { error ->
                    if (error is CancellationException || error !is Exception) {
                        throw error
                    }

                    currentCoroutineContext().ensureActive()
                }.collect { event ->
                    attempt = 0

                    if (isCurrentSession(expected)) {
                        emit(event)
                    }
                }

            if (!isCurrentSession(expected)) {
                break
            }

            delay(reconnectDelay(attempt))
            attempt = (attempt + 1).coerceAtMost(MAX_STEP)
        }
    }

    private fun observeAuthorizedGuild(guildId: String?, expected: Long): Flow<MobileRealtimeEvent> = flow {
        val token = authorizedSessionProvider.getValidSession()

        if (isCurrentSession(expected)) {
            val revisions = RealtimeRevisions()
            val events = mobileRealtimeClient.observeGuild(accessToken = token, guildId = guildId)

            emitAll(flow = events.filter { event -> revisions.accept(event = event) })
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
