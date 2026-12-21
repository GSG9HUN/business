package com.dc.melodiasmario.core.presentation.realtime

import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEventNames
import com.dc.melodiasmario.core.model.realtime.PlaylistRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeEvent
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.filterIsInstance
import kotlinx.coroutines.flow.flow

private const val ALL_PLAYLISTS = "*"

/** Filters one guild stream by playlist and preserves gateway resets after a reconnect or a database restore. */
fun Flow<RealtimeEvent>.playlistChanges(playlistId: String? = null): Flow<PlaylistRealtimeEvent> {
    val upstream = filterIsInstance<PlaylistRealtimeEvent>()

    return flow {
        var lastVersion: Long? = null

        upstream.collect { event ->
            val previous = lastVersion
            val reset = event.playlistId == ALL_PLAYLISTS
                && event.eventName == MobileRealtimeEventNames.PlaylistUpdated

            if (!reset && previous != null && event.version <= previous) {
                return@collect
            }

            lastVersion = event.version

            if (reset || playlistId == null || event.playlistId == playlistId) {
                emit(value = event)
            }
        }
    }
}
