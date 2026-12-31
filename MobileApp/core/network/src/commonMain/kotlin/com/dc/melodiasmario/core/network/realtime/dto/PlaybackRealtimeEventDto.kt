package com.dc.melodiasmario.core.network.realtime.dto

import com.dc.melodiasmario.core.model.realtime.PlaybackRealtimeEvent
import com.dc.melodiasmario.core.network.currenttrack.dto.PlaybackStatusDto
import kotlinx.serialization.Serializable

/**
 * Represents an authoritative playback snapshot received through SignalR.
 */
@Serializable
data class PlaybackRealtimeEventDto(
    val guildId: String,
    val eventName: String,
    val updatedAtUtc: String,
    val snapshot: PlaybackStatusDto,
    val version: Long = 0L,
    val reset: Boolean = false,
    val streamVersion: Long? = null,
    val originOperationId: String? = null
) {

    /** Maps the transport payload to the shared playback model. */
    fun toDomain(): PlaybackRealtimeEvent {
        return PlaybackRealtimeEvent(
            guildId = guildId,
            eventName = eventName,
            originOperationId = originOperationId,
            updatedAtUtc = updatedAtUtc,
            snapshot = snapshot.toDomain(),
            version = version,
            reset = reset,
            streamVersion = streamVersion
        )
    }
}
