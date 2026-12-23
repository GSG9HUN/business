package com.dc.melodiasmario.core.network.realtime

import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.combine

private const val UPDATE_SUBSCRIPTIONS = "UpdateSubscriptionsAsync"

private const val REQUEST_SNAPSHOT = "RequestSnapshotAsync"

/** Encodes subscription topics in a deterministic order. */
internal fun Set<RealtimeTopic>.queryValue(): String =
    sortedBy { topic -> topic.ordinal }
        .joinToString(separator = ",") { topic -> topic.name }

/**
 * Serializes SignalR subscription changes and snapshot requests.
 * Only successfully acknowledged requests are recorded.
 */
internal suspend fun synchronizeSubscriptions(
    initial: Set<RealtimeTopic>,
    topics: StateFlow<Set<RealtimeTopic>>,
    recovery: StateFlow<Map<RealtimeTopic, Long>>,
    guildId: String?,
    invoke: suspend (
        target: String,
        arguments: List<String>
    ) -> Unit
) {
    var acknowledged = initial

    val sent = mutableMapOf<RealtimeTopic, Long>()

    combine(topics, recovery) { requested, pending -> requested to pending }
        .collect { (requested, pending) ->

            if (requested != topics.value) {
                return@collect
            }

            if (requested != acknowledged) {
                invoke(UPDATE_SUBSCRIPTIONS, listOf(requested.queryValue()))

                acknowledged = requested
            }

            if (guildId == null) {
                return@collect
            }

            sent.keys.retainAll(elements = acknowledged)

            for ((topic, requestId) in pending) {
                if (topic !in acknowledged || topic !in topics.value) {
                    continue
                }

                if (sent[topic] == requestId) {
                    continue
                }

                if (recovery.value[topic] != requestId) {
                    continue
                }

                invoke(REQUEST_SNAPSHOT, listOf(guildId, topic.name))

                sent[topic] = requestId
            }
        }
}
