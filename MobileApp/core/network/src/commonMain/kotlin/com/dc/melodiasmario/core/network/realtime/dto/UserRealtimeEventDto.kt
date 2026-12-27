package com.dc.melodiasmario.core.network.realtime.dto

import com.dc.melodiasmario.core.model.realtime.UserRealtimeEvent
import kotlinx.serialization.Serializable

@Serializable
data class UserRealtimeEventDto(
    val eventName: String,
    val updatedAtUtc: String,
    val reset: Boolean = false
) {

    fun toDomain(): UserRealtimeEvent {
        return UserRealtimeEvent(
            eventName = eventName,
            updatedAtUtc = updatedAtUtc,
            reset = reset
        )
    }
}
