package com.dc.melodiasmario.core.domain.playbackmonitor

import com.dc.melodiasmario.core.model.playbackmonitor.CurrentPlaybackMonitorState
import com.dc.melodiasmario.core.model.playbackmonitor.RefreshTarget
import com.dc.melodiasmario.core.model.realtime.RealtimeEvent
import kotlinx.coroutines.flow.SharedFlow
import kotlinx.coroutines.flow.StateFlow

/**
 * Defines current playback monitor data operations independently of their concrete data sources.
 */
interface CurrentPlaybackMonitorRepository {
    /** Live accepted changes without replay or extra upstream subscriptions. */
    val changes: SharedFlow<RealtimeEvent>

    /**
     * Read-only playback snapshots and connection state observed by playback consumers.
     */
    val playbackMonitorState: StateFlow<CurrentPlaybackMonitorState>

    /** The notification requires only playback, without a queue or guild subscription. */
    val notificationState: StateFlow<CurrentPlaybackMonitorState>

    /**
     * Starts current playback monitor repository for the supplied configuration.
     */
    fun start(guildId: String)

    /**
     * Requests a fresh playback-monitor snapshot.
     */
    fun refresh(targets: Set<RefreshTarget> = RefreshTarget.entries.toSet())
}
