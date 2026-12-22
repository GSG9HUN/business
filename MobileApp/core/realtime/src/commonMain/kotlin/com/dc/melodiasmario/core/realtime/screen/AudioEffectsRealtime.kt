package com.dc.melodiasmario.core.realtime.screen

import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveGuildRealtimeUseCase
import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveRealtimeConnectionStateUseCase
import com.dc.melodiasmario.core.model.realtime.AudioEffectsRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
import com.dc.melodiasmario.core.realtime.events.audioEffectsChanges
import com.dc.melodiasmario.core.realtime.lifecycle.RealtimeRefreshObserver
import kotlinx.coroutines.flow.Flow
import org.koin.core.annotation.Factory

/** The editor owns its visible lifetime, draft and preset page. */
@Factory
class AudioEffectsRealtime(
    private val guild: ObserveGuildRealtimeUseCase,
    connection: ObserveRealtimeConnectionStateUseCase
) {
    /** Reconnect reads are needed only for streams without a gateway recovery event. */
    val fallback: RealtimeRefreshObserver = RealtimeRefreshObserver(
        connectionState = connection(),
        refreshIntervalMillis = FALLBACK_INTERVAL_MILLIS,
        refreshOnReconnect = false
    )

    /** Emits live changes, preset changes and recovery snapshots for the active guild. */
    fun changes(guildId: String): Flow<AudioEffectsRealtimeEvent> {
        return guild(guildId = guildId, topics = setOf(RealtimeTopic.AudioEffects))
            .audioEffectsChanges()
    }

    private companion object {
        const val FALLBACK_INTERVAL_MILLIS = 5_000L
    }
}
