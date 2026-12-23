package com.dc.melodiasmario.core.data.playbackmonitor

import com.dc.melodiasmario.core.model.currenttrack.CurrentTrack
import com.dc.melodiasmario.core.model.queue.Queue
import com.dc.melodiasmario.core.model.realtime.GuildBotStatusRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.PlaybackRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.QueueRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeEvent
import com.dc.melodiasmario.core.model.realtime.VersionedRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.VolumeRealtimeEvent
import kotlin.time.Instant

/** Keeps the latest complete payload for each independent guild stream. */
internal data class PlaybackSnapshots(
    private val playback: PlaybackRealtimeEvent? = null,
    private val volume: VolumeRealtimeEvent? = null,
    private val queue: QueueRealtimeEvent? = null,
    private val status: GuildBotStatusRealtimeEvent? = null
) {

    /** Rejects duplicate deliveries, older timestamps and mismatched payloads. */
    fun accept(event: RealtimeEvent): PlaybackSnapshots {
        return when (event) {
            is PlaybackRealtimeEvent -> {
                if (event.snapshot.guildId != event.guildId
                    || (!event.reset && event.version > 0L && event.version <= (playback?.version ?: -1L))
                    || isOlder(event = event, incoming = event.updatedAtUtc, previous = playback?.updatedAtUtc)
                    || !event.reset && event == playback
                ) {
                    return this
                }

                val newerVolume = volume?.takeIf { update -> !event.reset && update.version > event.version }
                copy(playback = event, volume = newerVolume)
            }

            is VolumeRealtimeEvent -> {
                val lastVersion = volume?.version ?: -1L

                if (!event.reset && event.version <= lastVersion) {
                    return this
                }

                copy(volume = event)
            }

            is QueueRealtimeEvent -> {
                if (event.snapshot.guildId != event.guildId
                    || (!event.reset && event.version > 0L && event.version <= (queue?.version ?: -1L))
                    || isOlder(event = event, incoming = event.updatedAtUtc, previous = queue?.updatedAtUtc)
                    || !event.reset && event == queue)
                {
                    return this
                }

                copy(queue = event)
            }

            is GuildBotStatusRealtimeEvent -> {
                if (isOlder(event = event, incoming = event.updatedAtUtc, previous = status?.updatedAtUtc) || !event.reset && event == status) {
                    return this
                }

                copy(status = event)
            }

            else -> this
        }
    }

    /** Overlays only streams received since the supplied checkpoint. */
    fun merge(base: CurrentTrack, since: PlaybackSnapshots): CurrentTrack {
        val newQueue = queue?.takeUnless { event -> event === since.queue }?.snapshot
        val newStatus = status?.takeUnless { event -> event === since.status }?.snapshot
        val newPlayback = playback?.takeUnless { event -> event === since.playback }?.snapshot

        val updated = newPlayback?.toCurrentTrack(
            queue = newQueue ?: Queue(
                guildId = base.guildId,
                trackCount = base.queueTrackCount,
                tracks = base.queuedTracks,
                displayTracks = base.displayTracks
            ),
            guild = null
        ) ?: base

        val useVolume = volume != null && (volume !== since.volume || newPlayback != null)

        return updated.copy(
            volumePercent = if (useVolume) volume.volumePercent else updated.volumePercent,
            guildName = base.guildName,
            guildIconUrl = base.guildIconUrl,
            guildBotStatus = newStatus ?: base.guildBotStatus,
            queuedTracks = newQueue?.tracks ?: base.queuedTracks,
            displayTracks = newQueue?.displayTracks ?: base.displayTracks,
            queueTrackCount = newQueue?.trackCount ?: base.queueTrackCount
        )
    }

    private fun parseTimestamp(timestamp: String): Instant? {
        return try {
            Instant.parse(input = timestamp)
        } catch (_: IllegalArgumentException) {
            null
        }
    }

    private fun isOlder(event: VersionedRealtimeEvent, incoming: String, previous: String?): Boolean {
        if (event.reset || event.version > 0L) {
            return false
        }

        val previousTime = previous?.let { timestamp -> parseTimestamp(timestamp = timestamp) } ?: return false
        val incomingTime = parseTimestamp(timestamp = incoming) ?: return false
        return incomingTime < previousTime
    }
}
