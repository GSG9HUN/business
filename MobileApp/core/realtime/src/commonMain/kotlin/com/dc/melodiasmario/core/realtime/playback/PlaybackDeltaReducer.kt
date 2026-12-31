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
    private var volume: VolumeRealtimeEvent? = null
    private var volumeVersion = -1L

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

        if (current != null && (event.version < current.version || !event.reset && event.version == current.version)) {
            return null
        }
        if ((event.streamVersion ?: -1L) < 0L) {
            throw RealtimeResynchronizationException(message = "Missing playback revision")
        }

        val newer = volume?.takeIf { update -> update.version > event.version }
        val accepted = if (newer == null) event else event.copy(snapshot = event.snapshot.copy(volumePercent = newer.volumePercent))

        volume = newer
        volumeVersion = maxOf(volumeVersion, event.version)
        playback = accepted
        return accepted
    }

    private fun applyPlaybackState(event: PlaybackStateDelta): PlaybackRealtimeEvent? {
        val current = requireBaseline(guildId = event.guildId, streamVersion = event.streamVersion)
            ?: return null

        if (event.version <= current.version) {
            throw RealtimeResynchronizationException(message = "Inconsistent playback version")
        }

        val track = current.snapshot.currentTrack

        if (track?.playbackOperationId != event.playbackOperationId || event.positionSeconds < 0) {
            throw RealtimeResynchronizationException(message = "Playback attempt does not match the current track")
        }

        val updated = current.copy(
            eventName = event.eventName,
            originOperationId = event.originOperationId,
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
        val current = requireBaseline(guildId = event.guildId, streamVersion = event.streamVersion)
            ?: return null

        if (event.version <= current.version) {
            throw RealtimeResynchronizationException(message = "Inconsistent playback version")
        }

        if (event.isRepeating && event.isRepeatingList) {
            throw RealtimeResynchronizationException(message = "Invalid repeat mode")
        }

        val updated = current.copy(
            eventName = event.eventName,
            originOperationId = event.originOperationId,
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

    private fun applyVolume(event: VolumeRealtimeEvent): VolumeRealtimeEvent? {
        if (event.version < volumeVersion || !event.reset && event.version == volumeVersion) {
            return null
        }
        volume = event
        volumeVersion = event.version
        playback = playback?.let { current -> current.copy(snapshot = current.snapshot.copy(volumePercent = event.volumePercent)) }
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
