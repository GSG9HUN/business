package com.dc.melodiasmario.core.realtime.screen

import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveGuildRealtimeUseCase
import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveRealtimeConnectionStateUseCase
import com.dc.melodiasmario.core.model.realtime.PlaylistRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
import com.dc.melodiasmario.core.realtime.events.playlistChanges
import com.dc.melodiasmario.core.realtime.lifecycle.RealtimeRefreshObserver
import com.dc.melodiasmario.core.realtime.lifecycle.whileScreenVisible
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.conflate
import org.koin.core.annotation.Factory

/** Observes all playlists of the selected guild. */
@Factory
class PlaylistsRealtime(private val guild: ObserveGuildRealtimeUseCase, connection: ObserveRealtimeConnectionStateUseCase) {
    /** Reconnect reads are needed only for streams without a gateway recovery event. */
    val fallback: RealtimeRefreshObserver = RealtimeRefreshObserver(
        connectionState = connection(),
        refreshIntervalMillis = FALLBACK_INTERVAL_MILLIS,
        refreshOnReconnect = false
    )

    /** One pending reload covers the entire list. */
    fun changes(guildId: String, isVisible: StateFlow<Boolean>): Flow<PlaylistRealtimeEvent> {
        return guild(guildId = guildId, topics = setOf(RealtimeTopic.Playlists))
            .playlistChanges()
            .conflate()
            .whileScreenVisible(isVisible = isVisible)
    }

    private companion object {
        const val FALLBACK_INTERVAL_MILLIS = 30_000L
    }
}
