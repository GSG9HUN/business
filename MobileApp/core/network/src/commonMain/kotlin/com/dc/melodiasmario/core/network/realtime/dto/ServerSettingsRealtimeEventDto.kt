package com.dc.melodiasmario.core.network.realtime.dto

import com.dc.melodiasmario.core.model.realtime.ServerSettingsRealtimeEvent
import kotlinx.serialization.Serializable

/** Represents a server settings change notification. */
@Serializable
data class ServerSettingsRealtimeEventDto(
    val guildId: String,
    val eventName: String,
    val updatedAtUtc: String,
    val version: Long = 0L,
    val reset: Boolean = false,
    val originOperationId: String? = null
) {

    /** Maps the notification to its domain representation. */
    fun toDomain(): ServerSettingsRealtimeEvent {
        return ServerSettingsRealtimeEvent(
            guildId = guildId,
            eventName = eventName,
            originOperationId = originOperationId,
            version = version,
            reset = reset,
            updatedAtUtc = updatedAtUtc
        )
    }
}
