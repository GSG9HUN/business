package com.dc.melodiasmario.core.realtime.screen

import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveRealtimeConnectionStateUseCase
import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveUserRealtimeUseCase
import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
import com.dc.melodiasmario.core.model.realtime.UserRealtimeEvent
import com.dc.melodiasmario.core.realtime.events.guildChanges
import com.dc.melodiasmario.core.realtime.lifecycle.RealtimeRefreshObserver
import com.dc.melodiasmario.core.realtime.lifecycle.whileScreenVisible
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.conflate
import org.koin.core.annotation.Factory

/** Listens to membership and permission changes before a guild is selected. */
@Factory
class GuildSelectorRealtime(private val user: ObserveUserRealtimeUseCase, connection: ObserveRealtimeConnectionStateUseCase) {
    /** Reconnect reads are needed only for streams without a gateway recovery event. */
    val fallback: RealtimeRefreshObserver = RealtimeRefreshObserver(
        connectionState = connection(),
        refreshIntervalMillis = FALLBACK_INTERVAL_MILLIS,
        refreshOnReconnect = true
    )

    /** Coalesces invalidations for the same account list while it is visible. */
    fun changes(isVisible: StateFlow<Boolean>): Flow<UserRealtimeEvent> {
        return user(topic = RealtimeTopic.Guilds)
            .guildChanges()
            .conflate()
            .whileScreenVisible(isVisible = isVisible)
    }

    private companion object {
        const val FALLBACK_INTERVAL_MILLIS = 60_000L
    }
}
