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
        topics: StateFlow<Set<RealtimeTopic>>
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

/** SignalR target shared by the native Android and Darwin clients. */
internal const val UPDATE_SUBSCRIPTIONS = "UpdateSubscriptionsAsync"

/** Serializes changes and compares the first emission with the URL used for the handshake. */
internal suspend fun StateFlow<Set<RealtimeTopic>>.applyChanges(
    initial: Set<RealtimeTopic>,
    update: suspend (topics: String) -> Unit
) {
    var acknowledged = initial

    collect { requested ->
        if (requested != acknowledged) {
            update(requested.queryValue())
            acknowledged = requested
        }
    }
}
