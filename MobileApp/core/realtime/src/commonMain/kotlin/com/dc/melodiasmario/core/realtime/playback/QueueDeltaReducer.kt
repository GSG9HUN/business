package com.dc.melodiasmario.core.realtime.playback

import com.dc.melodiasmario.core.model.currenttrack.Track
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEventNames
import com.dc.melodiasmario.core.model.realtime.QueueDelta
import com.dc.melodiasmario.core.model.realtime.QueueListDelta
import com.dc.melodiasmario.core.model.realtime.QueueRealtimeEvent
import com.dc.melodiasmario.core.realtime.session.RealtimeResynchronizationException

/** Single-writer state confined to one authenticated connection. */
internal class QueueDeltaReducer {
    private var baseline: QueueRealtimeEvent? = null

    /** Commits the two projections together only after both have been validated. */
    fun reduce(event: MobileRealtimeEvent): MobileRealtimeEvent? {
        val next = when (event) {
            is QueueRealtimeEvent -> {
                if (event.guildId != event.snapshot.guildId || event.snapshot.trackCount != event.snapshot.tracks.size || (event.streamVersion ?: -1L) < 0L) {
                    recover()
                }
                val current = baseline
                if (current != null && (event.version < current.version || (!event.reset && event.version == current.version))) {
                    return null
                }

                event
            }
            is QueueDelta -> apply(delta = event) ?: return null
            else -> return event
        }
        baseline = next
        return next
    }

    private fun apply(delta: QueueDelta): QueueRealtimeEvent? {
        val current = baseline ?: recover()
        if (current.guildId != delta.guildId) recover()
        when (RealtimeDeltaValidator.evaluate(currentVersion = current.streamVersion, incomingVersion = delta.streamVersion)) {
            DeltaDecision.Ignore -> return null
            DeltaDecision.Resynchronize -> recover()
            DeltaDecision.Apply -> Unit
        }
        if (delta.version <= current.version || delta.eventName !in operations) recover()

        val waiting = delta.tracks.rebuild(previous = current.snapshot.tracks)
        val history = delta.displayTracks.rebuild(previous = current.snapshot.displayTracks)
        return current.copy(
            eventName = delta.eventName,
            updatedAtUtc = delta.updatedAtUtc,
            version = delta.version,
            streamVersion = delta.streamVersion,
            reset = false,
            snapshot = current.snapshot.copy(trackCount = waiting.size, tracks = waiting, displayTracks = history)
        )
    }

    private fun QueueListDelta.rebuild(previous: List<Track>): List<Track> {
        val rows = mutableMapOf<String, Track>()
        for (row in previous) {
            if (rows.put(key = row.occurrenceId(), value = row) != null) recover()
        }
        val remaining = order.toMutableSet()
        if (remaining.size != order.size) recover()
        for (row in upserts) {
            val id = row.occurrenceId()
            if (!remaining.remove(element = id)) recover()
            rows[id] = row
        }
        return order.map { id -> rows[id] ?: recover() }
    }

    private fun Track.occurrenceId(): String = queueItemId?.takeIf { id -> id.isNotBlank() } ?: recover()

    private fun recover(): Nothing = throw RealtimeResynchronizationException(message = "Invalid queue projection or revision")

    private companion object {
        val operations = setOf(
            MobileRealtimeEventNames.QUEUE_ITEMS_ADDED,
            MobileRealtimeEventNames.QUEUE_ITEM_REMOVED,
            MobileRealtimeEventNames.QUEUE_ITEM_MOVED
        )
    }
}
