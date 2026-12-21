package com.dc.melodiasmario.core.presentation.realtime

import com.dc.melodiasmario.core.model.musicstatus.MusicStatus
import com.dc.melodiasmario.core.model.musicstatus.MusicStatusPart
import kotlinx.coroutines.yield

/** One screen and one guild own this queue on the presentation dispatcher. */
class MusicStatusRefreshQueue {
    private val pending = mutableSetOf<MusicStatusPart>()

    /** Last complete response for this guild. An unsuccessful read invalidates the baseline. */
    private var confirmed: MusicStatus? = null

    /** Store only results that have passed the caller's guild and job checks. */
    fun confirm(status: MusicStatus) {
        confirmed = status
    }

    /** Preserve different invalidations while a read is in flight. */
    fun request(parts: Set<MusicStatusPart>) {
        pending.addAll(elements = parts)
    }

    /** Called by a single keyed presentation job. Clear before suspending for the read. */
    suspend fun drain(read: suspend (parts: Set<MusicStatusPart>, previous: MusicStatus?) -> Unit) {
        while (pending.isNotEmpty()) {
            yield()
            val parts = pending.toSet()
            val previous = confirmed

            pending.clear()

            confirmed = null
            read(parts, previous)
        }
    }
}
