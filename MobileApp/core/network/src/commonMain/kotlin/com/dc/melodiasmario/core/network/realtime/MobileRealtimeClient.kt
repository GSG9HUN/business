package com.dc.melodiasmario.core.network.realtime

import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeConnectionState
import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.combine
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.withTimeoutOrNull
import kotlin.collections.iterator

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
    fun observeGuild(accessToken: String, guildId: String?, topics: StateFlow<Set<RealtimeTopic>>, recovery: StateFlow<Map<RealtimeTopic, Long>>): Flow<MobileRealtimeEvent>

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

internal const val REQUEST_SNAPSHOT = "RequestSnapshotAsync"
private const val RETRY_SNAPSHOT_MILLIS = 30_000L

/** One writer serializes topic changes and snapshot requests on both platforms. */
internal suspend fun StateFlow<Set<RealtimeTopic>>.applyChanges(
    initial: Set<RealtimeTopic>,
    recovery: StateFlow<Map<RealtimeTopic, Long>>,
    guildId: String?,
    invoke: suspend (target: String, arguments: List<String>) -> Unit
) {
    var acknowledged = initial
    val changes = combine(recovery) { topics, requests -> topics to requests }
    var sent = emptyMap<RealtimeTopic, Long>()

    while (true) {
        val requested = value
        val pending = recovery.value

        if (requested != acknowledged) {
            invoke(UPDATE_SUBSCRIPTIONS, listOf(requested.queryValue()))
            acknowledged = requested
        }

        val active = pending.filterKeys { topic -> topic in acknowledged }


        guildId?.let { id ->
            active.filter { (topic, revision) ->
                sent[topic] != revision &&
                    recovery.value[topic] == revision &&
                    topic in value
            }
            .keys
            .forEach { topic ->
                invoke(REQUEST_SNAPSHOT, listOf(id, topic.name))
            }
        }

        sent = active
        val observed = requested to pending

        when{
            active.isEmpty() -> changes.first { state -> state != observed }
            withTimeoutOrNull(timeMillis = RETRY_SNAPSHOT_MILLIS) {
                changes.first { state -> state != observed }
            } == null -> sent = emptyMap()
        }
    }
}
