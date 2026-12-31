package com.dc.melodiasmario.core.network.realtime.dto

import com.dc.melodiasmario.core.model.realtime.AudioEffectsRealtimeEvent
import kotlinx.serialization.Serializable

/**
 * Represents an audio effects realtime event
 * in the API transport contract.
 */
@Serializable
data class AudioEffectsRealtimeEventDto(
    val guildId: String,
    val eventName: String,
    val updatedAtUtc: String,
    val version: Long = 0L,
    val reset: Boolean = false,
    val originOperationId: String? = null
) {
    fun toDomain(): AudioEffectsRealtimeEvent =
        AudioEffectsRealtimeEvent(
            guildId = guildId,
            eventName = eventName,
            originOperationId = originOperationId,
            version = version,
            reset = reset,
            updatedAtUtc = updatedAtUtc
        )
}
