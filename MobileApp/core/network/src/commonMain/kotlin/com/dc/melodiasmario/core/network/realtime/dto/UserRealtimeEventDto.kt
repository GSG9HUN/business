package com.dc.melodiasmario.core.network.realtime.dto

import com.dc.melodiasmario.core.model.realtime.UserRealtimeEvent
import kotlinx.serialization.Serializable

/** Account changes can carry a mobile operation origin for favorite writes. */
@Serializable
data class UserRealtimeEventDto(
    val eventName: String,
    val updatedAtUtc: String,
    val reset: Boolean = false,
    val originOperationId: String? = null
) {

    /** Preserves the optional origin across the transport boundary. */
    fun toDomain(): UserRealtimeEvent {
        return UserRealtimeEvent(
            eventName = eventName,
            updatedAtUtc = updatedAtUtc,
            reset = reset,
            originOperationId = originOperationId
        )
    }
}
