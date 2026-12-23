package com.dc.melodiasmario.core.realtime.screen

import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveGuildRealtimeUseCase
import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveRealtimeConnectionStateUseCase
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEventNames
import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
import com.dc.melodiasmario.core.realtime.events.playlistChanges
import com.dc.melodiasmario.core.realtime.lifecycle.RealtimeRefreshObserver
import com.dc.melodiasmario.core.realtime.lifecycle.whileScreenVisible
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.mapNotNull
import org.koin.core.annotation.Factory

/** Observes one playlist and preserves deletions across consecutive updates. */
@Factory
class PlaylistTrackRealtime(private val guild: ObserveGuildRealtimeUseCase, connection: ObserveRealtimeConnectionStateUseCase) {
    /** Reconnect reads are needed only for streams without a gateway recovery event. */
    val fallback: RealtimeRefreshObserver = RealtimeRefreshObserver(
        connectionState = connection(),
        refreshIntervalMillis = FALLBACK_INTERVAL_MILLIS,
        refreshOnReconnect = false
    )

    /** The gateway wildcard reset is also a refresh for the displayed playlist. */
    fun changes(guildId: String, playlistId: String, isVisible: StateFlow<Boolean>): Flow<PlaylistDetailChange> {
        return guild(guildId = guildId, topics = setOf(RealtimeTopic.Playlists))
            .playlistChanges(playlistId = playlistId)
            .mapNotNull { event ->
                when (event.eventName) {
                    MobileRealtimeEventNames.PLAYLIST_DELETED -> PlaylistDetailChange.Deleted
                    MobileRealtimeEventNames.PLAYLIST_UPDATED,
                    MobileRealtimeEventNames.PLAYLIST_TRACKS_CHANGED -> PlaylistDetailChange.Refresh
                    else -> null
                }
            }
            .whileScreenVisible(isVisible = isVisible)
    }

    private companion object {
        const val FALLBACK_INTERVAL_MILLIS = 15_000L
    }
}
