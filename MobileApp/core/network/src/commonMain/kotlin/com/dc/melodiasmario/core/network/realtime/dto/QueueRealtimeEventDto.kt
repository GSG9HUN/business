package com.dc.melodiasmario.core.network.realtime.dto

import com.dc.melodiasmario.core.model.realtime.QueueRealtimeEvent
import com.dc.melodiasmario.core.network.queue.dto.QueueDto
import kotlinx.serialization.Serializable

/**
 * Represents an authoritative queue snapshot received through SignalR.
 */
@Serializable
data class QueueRealtimeEventDto(
    val guildId: String,
    val eventName: String,
    val updatedAtUtc: String,
    val snapshot: QueueDto,
    val version: Long = 0L,
    val reset: Boolean = false,
    val streamVersion: Long? = null,
    val originOperationId: String? = null
) {

    /** Maps the transport payload to the shared queue model. */
    fun toDomain(): QueueRealtimeEvent {
        return QueueRealtimeEvent(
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
