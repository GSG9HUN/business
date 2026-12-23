package com.dc.melodiasmario.core.data.realtime

import com.dc.melodiasmario.core.data.audioeffect.ConfirmedAudioEffectsReads
import com.dc.melodiasmario.core.data.auth.AuthSessionMemoryCache
import com.dc.melodiasmario.core.data.auth.AuthorizedSessionProvider
import com.dc.melodiasmario.core.domain.realtime.RealtimeRepository
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeConnectionState
import com.dc.melodiasmario.core.model.realtime.RealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
import com.dc.melodiasmario.core.model.realtime.UserRealtimeEvent
import com.dc.melodiasmario.core.network.realtime.MobileRealtimeClient
import com.dc.melodiasmario.core.realtime.session.RealtimeSession
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.SupervisorJob
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.emitAll
import kotlinx.coroutines.flow.filter
import kotlinx.coroutines.flow.filterIsInstance
import kotlinx.coroutines.flow.flow
import org.koin.core.annotation.Single

/** Shares one authenticated connection across active guild and user topics. */
@Single(binds = [RealtimeRepository::class])
class RealtimeRepositoryImpl(
    private val authorizedSessionProvider: AuthorizedSessionProvider,
    private val mobileRealtimeClient: MobileRealtimeClient,
    private val confirmedReads: ConfirmedAudioEffectsReads,
    private val sessions: AuthSessionMemoryCache
) : RealtimeRepository {
    override val connectionState: StateFlow<RealtimeConnectionState> = mobileRealtimeClient.connectionState

    private val subscriptions = RealtimeSession(
        scope = CoroutineScope(context = SupervisorJob() + Dispatchers.Default),
        generation = sessions.generation,
        open = ::open,
        invalidateAudioEffects = confirmedReads::invalidate,
        stop = mobileRealtimeClient::disconnect
    )

    override fun observeGuildRealtime(guildId: String, topics: Set<RealtimeTopic>): Flow<RealtimeEvent> =
        subscriptions.events(guildId = guildId, topics = topics)
            .filterIsInstance<RealtimeEvent>()
            .filter { event -> event.guildId == guildId }

    override fun observeUserRealtime(topic: RealtimeTopic): Flow<UserRealtimeEvent> =
        subscriptions.events(guildId = null, topics = setOf(topic)).filterIsInstance<UserRealtimeEvent>()

    override suspend fun disconnect() = subscriptions.disconnect()

    private fun open(guildId: String?, topics: StateFlow<Set<RealtimeTopic>>, recovery: StateFlow<Map<RealtimeTopic, Long>>, expectedGeneration: Long): Flow<MobileRealtimeEvent> = flow {
        val token = authorizedSessionProvider.getValidSession()

        if (sessions.generation.value == expectedGeneration) {
            emitAll(flow = mobileRealtimeClient.observeGuild(accessToken = token, guildId = guildId, topics = topics, recovery = recovery))
        }
    }
}
