package com.dc.melodiasmario.core.realtime.screen

import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveGuildRealtimeUseCase
import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveRealtimeConnectionStateUseCase
import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
import com.dc.melodiasmario.core.model.realtime.ServerSettingsRealtimeEvent
import com.dc.melodiasmario.core.realtime.events.serverSettingsChanges
import com.dc.melodiasmario.core.realtime.lifecycle.RealtimeRefreshObserver
import com.dc.melodiasmario.core.realtime.lifecycle.whileScreenVisible
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.conflate
import kotlinx.coroutines.flow.onEach
import org.koin.core.annotation.Factory

/** Observes the selected guild preferences independently of the audio editor. */
@Factory
class ServerSettingsRealtime(
    private val guild: ObserveGuildRealtimeUseCase,
    connection: ObserveRealtimeConnectionStateUseCase
) {
    /** Reconnect reads are needed only for streams without a gateway recovery event. */
    val fallback: RealtimeRefreshObserver = RealtimeRefreshObserver(
        connectionState = connection(),
        refreshIntervalMillis = FALLBACK_INTERVAL_MILLIS,
        refreshOnReconnect = false
    )

    /** Allows the screen to finish a local operation before reading server preferences. */
    fun changes(
        guildId: String,
        isVisible: StateFlow<Boolean>,
        awaitReady: suspend () -> Unit
    ): Flow<ServerSettingsRealtimeEvent> {
        return guild(guildId = guildId, topics = setOf(RealtimeTopic.Settings))
            .serverSettingsChanges()
            .conflate()
            .onEach { awaitReady() }
            .whileScreenVisible(isVisible = isVisible)
    }

    private companion object {
        const val FALLBACK_INTERVAL_MILLIS = 30_000L
    }
}
