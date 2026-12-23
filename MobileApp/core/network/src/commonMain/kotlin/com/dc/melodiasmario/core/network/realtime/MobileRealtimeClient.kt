package com.dc.melodiasmario.core.network.realtime

import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeConnectionState
import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.StateFlow

/**
 * Provides the platform-specific realtime transport.
 */
expect class MobileRealtimeClient() {

    /** Exposes the current transport connection state. */
    val connectionState: StateFlow<RealtimeConnectionState>

    /**
     * Observes realtime events for the authenticated session
     * and applies subscription and recovery requests.
     */
    fun observeGuild(
        accessToken: String,
        guildId: String?,
        topics: StateFlow<Set<RealtimeTopic>>,
        recovery: StateFlow<Map<RealtimeTopic, Long>>
    ): Flow<MobileRealtimeEvent>

    /** Disconnects the active realtime transport. */
    suspend fun disconnect()
}
