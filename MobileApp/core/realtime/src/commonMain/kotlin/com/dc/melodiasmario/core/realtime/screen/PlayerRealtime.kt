package com.dc.melodiasmario.core.realtime.screen

import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveGuildRealtimeUseCase
import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveRealtimeConnectionStateUseCase
import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveUserRealtimeUseCase
import com.dc.melodiasmario.core.model.musicstatus.MusicStatusPart
import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
import com.dc.melodiasmario.core.model.realtime.UserRealtimeEvent
import com.dc.melodiasmario.core.realtime.events.favoriteChanges
import com.dc.melodiasmario.core.realtime.events.musicStatusChanges
import com.dc.melodiasmario.core.realtime.lifecycle.RealtimeRefreshObserver
import com.dc.melodiasmario.core.realtime.lifecycle.whileScreenVisible
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.conflate
import kotlinx.coroutines.flow.onEach
import org.koin.core.annotation.Factory

/** Current Track and Discovery use the same favorite and music summary streams. */
@Factory
class PlayerRealtime(
    private val guild: ObserveGuildRealtimeUseCase,
    private val user: ObserveUserRealtimeUseCase,
    connection: ObserveRealtimeConnectionStateUseCase
) {
    /** Reconnect reads are needed only for streams without a gateway recovery event. */
    val fallback: RealtimeRefreshObserver = RealtimeRefreshObserver(
        connectionState = connection(),
        refreshIntervalMillis = FALLBACK_INTERVAL_MILLIS,
        refreshOnReconnect = true
    )

    /** Wait inside the visible subscription so hiding the screen also cancels a pending UI wait. */
    fun favorites(isVisible: StateFlow<Boolean>, awaitReady: suspend () -> Unit): Flow<UserRealtimeEvent> {
        return user(topic = RealtimeTopic.Favorites)
            .favoriteChanges()
            .conflate()
            .onEach { awaitReady() }
            .whileScreenVisible(isVisible = isVisible)
    }

    /** Preset edits alone do not change the confirmed sound shown in the player. */
    fun musicStatus(guildId: String, isVisible: StateFlow<Boolean>): Flow<Set<MusicStatusPart>> {
        return guild(guildId = guildId, topics = setOf(RealtimeTopic.AudioEffects, RealtimeTopic.Settings))
            .musicStatusChanges()
            .whileScreenVisible(isVisible = isVisible)
    }

    private companion object {
        const val FALLBACK_INTERVAL_MILLIS = 30_000L
    }
}
