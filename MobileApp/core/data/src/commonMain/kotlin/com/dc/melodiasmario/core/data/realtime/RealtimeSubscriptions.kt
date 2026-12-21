package com.dc.melodiasmario.core.data.realtime

import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
import com.dc.melodiasmario.core.model.realtime.topic
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.CoroutineStart
import kotlinx.coroutines.NonCancellable
import kotlinx.coroutines.channels.awaitClose
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.buffer
import kotlinx.coroutines.flow.channelFlow
import kotlinx.coroutines.launch
import kotlinx.coroutines.sync.Mutex
import kotlinx.coroutines.sync.withLock
import kotlinx.coroutines.withContext

/**
 * Coordinates realtime subscriptions across active screens
 * and authentication sessions.
 */
internal class RealtimeSubscriptions(
    scope: CoroutineScope,
    private val generation: StateFlow<Long>,
    connect: (target: RealtimeTarget, topics: StateFlow<Set<RealtimeTopic>>) -> Flow<MobileRealtimeEvent>,
    stop: suspend () -> Unit
) {

    private val mutex = Mutex()

    private val registry = RealtimeSubscriptionRegistry()

    private val connectionManager = RealtimeConnectionManager(
        scope = scope,
        generation = generation,
        connect = connect,
        stop = stop
    )

    init {
        scope.launch { generation.collect { updateSubscriptions() } }
    }

    fun events(guildId: String?, topics: Set<RealtimeTopic>): Flow<MobileRealtimeEvent> {
        return channelFlow {
            require(value = topics.isNotEmpty())
            val target = RealtimeTarget(guildId = guildId, generation = generation.value, topics = topics.toSet())

            val collector = launch(start = CoroutineStart.UNDISPATCHED) {
                connectionManager.events.collect { (source, event) ->
                    if (target.accepts(source = source) && event.topic() in target.topics) {
                        send(element = event)
                    }
                }
            }

            val subscription = RealtimeSubscription(
                target = target,
                close = {
                    collector.cancel()
                    channel.close()
                }
            )

            try {
                register(subscription = subscription)

                awaitClose { }
            } finally {
                collector.cancel()

                withContext(context = NonCancellable) {
                    unregister(subscription = subscription)
                }
            }
        }.buffer(capacity = 0)
    }

    suspend fun disconnect() {
        mutex.withLock {
            withContext(context = NonCancellable) {
                registry.clear()

                connectionManager.disconnect()
            }
        }
    }

    private suspend fun register(subscription: RealtimeSubscription) {
        updateSubscriptions { registry.register(subscription = subscription) }
    }

    private suspend fun unregister(subscription: RealtimeSubscription) {
        updateSubscriptions { registry.unregister(subscription = subscription) }
    }

    private suspend fun updateSubscriptions(operation: () -> Unit = {}) {
        mutex.withLock {
            withContext(context = NonCancellable) {
                operation()

                registry.removeExpired(generation = generation.value)

                connectionManager.updateConnection(target = registry.resolveTarget())
            }
        }
    }

    private fun RealtimeTarget.accepts(source: RealtimeTarget): Boolean {
        return generation == source.generation &&
            generation == this@RealtimeSubscriptions.generation.value &&
            (guildId == null || guildId == source.guildId)
    }
}
