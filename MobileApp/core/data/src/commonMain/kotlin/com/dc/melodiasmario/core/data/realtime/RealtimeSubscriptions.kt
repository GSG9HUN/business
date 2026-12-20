package com.dc.melodiasmario.core.data.realtime

import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEvent
import kotlinx.coroutines.*
import kotlinx.coroutines.channels.awaitClose
import kotlinx.coroutines.flow.*
import kotlinx.coroutines.sync.Mutex
import kotlinx.coroutines.sync.withLock

/** Shares one transport. A guild connection also receives the current user's events. */
internal class RealtimeSubscriptions(
    private val scope: CoroutineScope,
    private val generation: StateFlow<Long>,
    private val connect: (String?, Long) -> Flow<MobileRealtimeEvent>,
    private val stop: suspend () -> Unit
) {
    private data class Target(val guildId: String?, val generation: Long)
    private class Lease(val target: Target, val finish: () -> Unit)
    private val mutex = Mutex()
    private val leases = mutableListOf<Lease>()
    private val bus = MutableSharedFlow<Pair<Target, MobileRealtimeEvent>>()
    private var active: Target? = null
    private var reader: Job? = null

    init {
        scope.launch { generation.collect { mutex.withLock { reconcile() } } }
    }

    fun events(guildId: String?): Flow<MobileRealtimeEvent> = channelFlow {
        val account = generation.value

        val collector = launch(start = CoroutineStart.UNDISPATCHED) {
            bus.collect { (target, event) ->
                if (target.generation == account && target.generation == generation.value && (guildId == null || target.guildId == guildId)) {
                    send(event)
                }
            }
        }

        val lease = Lease(Target(guildId, account)) {
            collector.cancel()
            channel.close()
        }
        try {
            mutex.withLock {
                leases.add(lease)
                reconcile()
            }

            awaitClose { }
        } finally {
            collector.cancel()
            withContext(NonCancellable) {
                mutex.withLock {
                    leases.remove(lease)
                    reconcile()
                }
            }
        }
    }.buffer(0)

    suspend fun disconnect() {
        mutex.withLock {
            leases.forEach { it.finish() }
            leases.clear()
            reconcile()
        }
    }

    /** The most recently requested live guild wins. User-only observers never evict it. */
    private suspend fun reconcile() {
        val current = generation.value
        leases.removeAll { lease ->
            val expired = lease.target.generation != current

            if (expired) {
                lease.finish()
            }

            expired
        }
        val next = (leases.lastOrNull { it.target.guildId != null } ?: leases.lastOrNull())?.target

        if (next == active) {
            return
        }

        withContext(NonCancellable) {
            reader?.cancelAndJoin()

            if (active != null) {
                stop()
            }

            active = next
            reader = next?.let { target ->
                scope.launch {
                    connect(target.guildId, target.generation).collect { event ->
                        if (target.generation == generation.value) {
                            bus.emit(target to event)
                        }
                    }
                }
            }
        }
    }
}
