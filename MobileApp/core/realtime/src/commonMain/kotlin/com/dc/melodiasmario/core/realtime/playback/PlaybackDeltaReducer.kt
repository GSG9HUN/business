package com.dc.melodiasmario.core.realtime.playback

import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.PlaybackRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.PlaybackStateDelta
import com.dc.melodiasmario.core.model.realtime.RepeatModeDelta
import com.dc.melodiasmario.core.model.realtime.VolumeRealtimeEvent
import com.dc.melodiasmario.core.realtime.session.RealtimeResynchronizationException

/**
 * Reconstructs complete playback snapshots from incremental updates.
 *
 * One instance belongs to one authenticated realtime connection.
 * All updates must be processed sequentially.
 */
internal class PlaybackDeltaReducer {

    private var playback: PlaybackRealtimeEvent? = null

    /**
     * Returns a complete event, ignores duplicates or requests recovery.
     */
    fun reduce(event: MobileRealtimeEvent): MobileRealtimeEvent? {
        return when (event) {
            is PlaybackRealtimeEvent -> acceptSnapshot(event = event)
            is PlaybackStateDelta -> applyPlaybackState(event = event)
            is RepeatModeDelta -> applyRepeatMode(event = event)
            is VolumeRealtimeEvent -> applyVolume(event = event)
            else -> event
        }
    }

    private fun acceptSnapshot(event: PlaybackRealtimeEvent): PlaybackRealtimeEvent? {
        if (event.guildId != event.snapshot.guildId) {
            throw RealtimeResynchronizationException(
                message = "Playback snapshot guild mismatch"
            )
        }

        val current = playback

        if (!event.reset && event.version > 0L && current != null && event.version <= current.version) {
            return null
        }

        playback = event

        return event
    }

    private fun applyPlaybackState(event: PlaybackStateDelta): PlaybackRealtimeEvent? {
        val current = requireBaseline(
            guildId = event.guildId,
            streamVersion = event.streamVersion
        ) ?: return null

        val track = current.snapshot.currentTrack

        if (track?.playbackOperationId != event.playbackOperationId || event.positionSeconds < 0) {
            throw RealtimeResynchronizationException(message = "Playback attempt does not match the current track")
        }

        val updated = current.copy(
            eventName = event.eventName,
            version = event.version,
            streamVersion = event.streamVersion,
            reset = false,
            updatedAtUtc = event.positionUpdatedAtUtc,
            snapshot = current.snapshot.copy(
                isPlaying = !event.isPaused,
                isPaused = event.isPaused,
                positionSeconds = event.positionSeconds,
                updatedAtUtc = event.positionUpdatedAtUtc
            )
        )

        playback = updated

        return updated
    }

    private fun applyRepeatMode(event: RepeatModeDelta): PlaybackRealtimeEvent? {
        val current = requireBaseline(
            guildId = event.guildId,
            streamVersion = event.streamVersion
        ) ?: return null

        if (event.isRepeating && event.isRepeatingList) {
            throw RealtimeResynchronizationException(message = "Invalid repeat mode")
        }

        val updated = current.copy(
            eventName = event.eventName,
            version = event.version,
            streamVersion = event.streamVersion,
            reset = false,
            snapshot = current.snapshot.copy(
                isRepeating = event.isRepeating,
                isRepeatingList = event.isRepeatingList
            )
        )

        playback = updated

        return updated
    }

    private fun applyVolume(event: VolumeRealtimeEvent): VolumeRealtimeEvent {
        val current = playback ?: return event

        if (current.guildId == event.guildId && (event.reset || event.version > current.version)) {
            playback = current.copy(
                snapshot = current.snapshot.copy(
                    volumePercent = event.volumePercent
                )
            )
        }

        return event
    }

    private fun requireBaseline(guildId: String, streamVersion: Long): PlaybackRealtimeEvent? {
        val current = playback

        if (current == null || current.guildId != guildId) {
            throw RealtimeResynchronizationException(message = "Missing playback baseline")
        }

        return when (RealtimeDeltaValidator.evaluate(currentVersion = current.streamVersion, incomingVersion = streamVersion)) {
            DeltaDecision.Apply -> current

            DeltaDecision.Ignore -> null

            DeltaDecision.Resynchronize -> throw RealtimeResynchronizationException(message = "Missing playback stream revision")
        }
    }
}
