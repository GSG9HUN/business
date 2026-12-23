package com.dc.melodiasmario.core.data.playbackmonitor

import com.dc.melodiasmario.core.model.playbackmonitor.RefreshTarget
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.flow.getAndUpdate
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.yield

/** A single reader drains the union of pending resources for one active guild. */
internal class PendingRefreshes(initial: Set<RefreshTarget> = RefreshTarget.entries.toSet()) {
    private val pending = MutableStateFlow(value = initial.toSet())

    /** Merges demand without dropping requests for other endpoints. */
    fun request(targets: Set<RefreshTarget>) {
        pending.update { current -> current + targets }
    }

    /** Batches requests made in the same dispatcher turn before the atomic exchange. */
    suspend fun take(allowed: Set<RefreshTarget> = RefreshTarget.entries.toSet()): Set<RefreshTarget> {
        pending.first { targets -> targets.any { target -> target in allowed } }
        yield()
        return pending.getAndUpdate { targets -> targets - allowed }.intersect(other = allowed)
    }
}
