package com.dc.melodiasmario.core.network.realtime

import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeConnectionState
import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.StateFlow

/**
 * Provides mobile realtime client for the realtime layer.
 */
expect class MobileRealtimeClient() {
    /**
     * Connection state exposed by mobile realtime client.
     */
    val connectionState: StateFlow<RealtimeConnectionState>

    /**
     * Observes realtime events for the requested guild.
     */
    fun observeGuild(
        accessToken: String,
        guildId: String?,
        topics: Set<RealtimeTopic>
    ): Flow<MobileRealtimeEvent>

    /**
     * Disconnects the realtime transport and releases its active subscription.
     */
    suspend fun disconnect()
}

/** Encodes only fixed ASCII enum names in a deterministic order. */
internal fun Set<RealtimeTopic>.queryValue(): String {
    return sortedBy { topic -> topic.ordinal }.joinToString(separator = ",") { topic -> topic.name }
}
