package com.dc.melodiasmario.core.network.realtime.dto

import com.dc.melodiasmario.core.model.realtime.PlaybackStateDelta
import kotlinx.serialization.Serializable

/**
 * Represents a position or pause-state change received through SignalR.
 */
@Serializable
data class PlaybackStateDeltaDto(
    val guildId: String,
    val eventName: String,
    val version: Long,
    val streamVersion: Long,
    val playbackOperationId: String,
    val isPaused: Boolean,
    val positionSeconds: Int,
    val positionUpdatedAtUtc: String,
    val originOperationId: String? = null
) {

    /** Maps the payload to an incremental playback update. */
    fun toDomain(): PlaybackStateDelta {
        return PlaybackStateDelta(
            guildId = guildId,
            eventName = eventName,
            originOperationId = originOperationId,
            version = version,
            streamVersion = streamVersion,
            playbackOperationId = playbackOperationId,
            isPaused = isPaused,
            positionSeconds = positionSeconds,
            positionUpdatedAtUtc = positionUpdatedAtUtc
        )
    }
}
