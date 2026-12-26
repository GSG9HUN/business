package com.dc.melodiasmario.core.realtime.playback

import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveGuildRealtimeUseCase
import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveRealtimeConnectionStateUseCase
import com.dc.melodiasmario.core.model.realtime.RealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
import com.dc.melodiasmario.core.realtime.lifecycle.RealtimeRefreshObserver
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.combine
import kotlinx.coroutines.flow.distinctUntilChanged
import org.koin.core.annotation.Factory

/** Selects the single upstream subscription for all consumers of the shared playback monitor. */
@Factory
class PlaybackRealtime(private val guild: ObserveGuildRealtimeUseCase, connection: ObserveRealtimeConnectionStateUseCase) {
    /** The gateway supplies a playback snapshot after a successful join. */
    val fallback: RealtimeRefreshObserver = RealtimeRefreshObserver(
        connectionState = connection(),
        refreshIntervalMillis = FALLBACK_INTERVAL_MILLIS,
        refreshOnReconnect = false
    )

    /** A null audience cancels the subscription and the fallback worker together. */
    fun audience(screens: StateFlow<Int>, notifications: StateFlow<Int>): Flow<PlaybackAudience?> {
        return screens.combine(flow = notifications) { screenCount, notificationCount ->
            when {
                screenCount > 0 -> PlaybackAudience.Screen
                notificationCount > 0 -> PlaybackAudience.Notification
                else -> null
            }
        }.distinctUntilChanged()
    }

    /** Selects the realtime topics required by the active audience. */
    fun events(guildId: String, audience: PlaybackAudience): Flow<RealtimeEvent> {
        val topics = when (audience) {
            PlaybackAudience.Screen -> setOf(
                RealtimeTopic.Playback,
                RealtimeTopic.Volume,
                RealtimeTopic.Queue,
                RealtimeTopic.BotStatus,
                RealtimeTopic.AudioEffects
            )

            PlaybackAudience.Notification -> setOf(
                RealtimeTopic.Playback,
                RealtimeTopic.Volume
            )
        }

        return guild(guildId = guildId, topics = topics)
    }

    private companion object {
        const val FALLBACK_INTERVAL_MILLIS = 15_000L
    }
}
