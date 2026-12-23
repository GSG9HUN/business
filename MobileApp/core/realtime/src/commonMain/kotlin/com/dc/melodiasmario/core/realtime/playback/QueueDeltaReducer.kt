package com.dc.melodiasmario.core.realtime.playback

import com.dc.melodiasmario.core.model.currenttrack.Track
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEventNames
import com.dc.melodiasmario.core.model.realtime.QueueDelta
import com.dc.melodiasmario.core.model.realtime.QueueListDelta
import com.dc.melodiasmario.core.model.realtime.QueueRealtimeEvent
import com.dc.melodiasmario.core.realtime.session.RealtimeResynchronizationException

/**
 * Reconstructs queue snapshots from incremental changes.
 *
 * One instance belongs to a single authenticated connection.
 * Events must be processed sequentially.
 */
internal class QueueDeltaReducer {

    private var baseline: QueueRealtimeEvent? = null

    /**
     * Publishes a new baseline only after both queue
     * projections have been successfully validated.
     */
    fun reduce(event: MobileRealtimeEvent): MobileRealtimeEvent? {
        val next = when (event) {
            is QueueRealtimeEvent -> acceptSnapshot(event = event)
            is QueueDelta -> applyDelta(delta = event)
            else -> return event
        }

        return next?.also { accepted -> baseline = accepted }
    }

    private fun acceptSnapshot(event: QueueRealtimeEvent): QueueRealtimeEvent? {
        val current = baseline
        val snapshot = event.snapshot

        if (event.guildId != snapshot.guildId) {
            recover(message = "Queue snapshot guild mismatch")
        }

        if (snapshot.trackCount != snapshot.tracks.size) {
            recover(message = "Invalid queue track count")
        }

        val streamVersion = event.streamVersion ?: recover(message = "Missing queue stream revision")

        if (streamVersion < 0L) {
            recover(message = "Invalid queue stream revision")
        }

        if (current == null) {
            return event
        }

        return when {
            event.version < current.version -> null

            event.version == current.version && !event.reset -> null

            else -> event
        }
    }

    private fun applyDelta(delta: QueueDelta): QueueRealtimeEvent? {
        val current = baseline ?: recover(message = "Missing queue baseline")

        if (current.guildId != delta.guildId) {
            recover(message = "Queue delta guild mismatch")
        }

        val decision = RealtimeDeltaValidator.evaluate(
            currentVersion = current.streamVersion,
            incomingVersion = delta.streamVersion
        )

        return when (decision) {
            DeltaDecision.Ignore -> null

            DeltaDecision.Resynchronize -> recover(
                message = "Missing queue stream revision"
            )

            DeltaDecision.Apply -> current.merge(delta = delta)
        }
    }

    private fun QueueRealtimeEvent.merge(delta: QueueDelta): QueueRealtimeEvent {
        if (delta.version <= version) {
            recover(message = "Inconsistent queue event version")
        }

        if (delta.eventName !in operations) {
            recover(message = "Unsupported queue operation")
        }

        val waiting = delta.tracks.rebuild(previous = snapshot.tracks)

        val history = delta.displayTracks.rebuild(previous = snapshot.displayTracks)

        return copy(
            eventName = delta.eventName,
            updatedAtUtc = delta.updatedAtUtc,
            version = delta.version,
            streamVersion = delta.streamVersion,
            reset = false,
            snapshot = snapshot.copy(
                trackCount = waiting.size,
                tracks = waiting,
                displayTracks = history
            )
        )
    }

    private fun QueueListDelta.rebuild(previous: List<Track>): List<Track> {
        val rows = previous.associateByTo(destination = mutableMapOf()) { track -> track.occurrenceId() }

        if (rows.size != previous.size) {
            recover(message = "Duplicate queue item identifier")
        }

        val remaining = order.toMutableSet()

        if (remaining.size != order.size) {
            recover(message = "Duplicate queue item in order")
        }

        upserts.forEach { track ->
            val id = track.occurrenceId()

            if (!remaining.remove(element = id)) {
                recover(message = "Invalid or duplicate queue upsert")
            }

            rows[id] = track
        }

        return order.map { id -> rows[id] ?: recover(message = "Unknown queue item identifier") }
    }

    private fun Track.occurrenceId(): String = queueItemId?.takeIf { id -> id.isNotBlank() } ?: recover(message = "Missing queue item identifier")

    private fun recover(message: String): Nothing = throw RealtimeResynchronizationException(message = message)

    private companion object {
        val operations = setOf(
            MobileRealtimeEventNames.QUEUE_ITEMS_ADDED,
            MobileRealtimeEventNames.QUEUE_ITEM_REMOVED,
            MobileRealtimeEventNames.QUEUE_ITEM_MOVED
        )
    }
}
