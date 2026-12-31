package com.dc.melodiasmario.core.realtime.playback

import com.dc.melodiasmario.core.model.currenttrack.Track
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeEventNames
import com.dc.melodiasmario.core.model.realtime.QueueDelta
import com.dc.melodiasmario.core.model.realtime.QueueListDelta
import com.dc.melodiasmario.core.model.realtime.QueueRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.QueueRevision
import com.dc.melodiasmario.core.realtime.session.RealtimeResynchronizationException

/**
 * Reconstructs complete queue snapshots from incremental updates.
 *
 * One reducer belongs to one authenticated realtime connection.
 * All events must be processed sequentially.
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

            is QueueRevision -> {
                verifyRevision(revision = event)
                return null
            }

            else -> return event
        }

        return next?.also { accepted -> baseline = accepted }
    }

    private fun acceptSnapshot(event: QueueRealtimeEvent): QueueRealtimeEvent? {
        val snapshot = event.snapshot

        if (event.guildId != snapshot.guildId) {
            recover(message = "Queue snapshot guild mismatch")
        }

        if (snapshot.trackCount != snapshot.tracks.size) {
            recover(message = "Invalid queue track count")
        }

        val streamVersion = event.streamVersion
            ?: recover(message = "Missing queue stream revision")

        if (streamVersion < 0L) {
            recover(message = "Invalid queue stream revision")
        }

        val current = baseline ?: return event

        if (current.guildId != event.guildId) {
            recover(message = "Queue baseline guild mismatch")
        }

        val currentStreamVersion = current.streamVersion
            ?: recover(message = "Missing current queue revision")

        return when {
            event.version < current.version -> null

            streamVersion < currentStreamVersion -> null

            !event.reset && event.version == current.version -> null

            else -> event
        }
    }

    private fun applyDelta(delta: QueueDelta): QueueRealtimeEvent? {
        val current = baseline
            ?: recover(message = "Missing queue baseline")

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

    private fun verifyRevision(revision: QueueRevision) {
        val current = baseline
            ?: recover(message = "Missing queue revision baseline")

        if (current.guildId != revision.guildId) {
            recover(message = "Queue revision guild mismatch")
        }

        if (revision.streamVersion < 0L) {
            recover(message = "Invalid queue revision")
        }

        val currentVersion = current.streamVersion
            ?: recover(message = "Missing current queue revision")

        if (revision.streamVersion > currentVersion) {
            recover(message = "Queue revision mismatch. Current=${currentVersion}, expected=${revision.streamVersion}")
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
            originOperationId = delta.originOperationId,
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

    private fun Track.occurrenceId(): String {
        return queueItemId?.takeIf { id -> id.isNotBlank() } ?: recover(message = "Missing queue item identifier")
    }

    private fun recover(message: String): Nothing {
        throw RealtimeResynchronizationException(message = message)
    }

    private companion object {
        val operations = setOf(
            RealtimeEventNames.QUEUE_ITEMS_ADDED,
            RealtimeEventNames.QUEUE_ITEM_REMOVED,
            RealtimeEventNames.QUEUE_ITEM_MOVED
        )
    }
}
