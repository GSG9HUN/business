package com.dc.melodiasmario.core.network.realtime.dto

import com.dc.melodiasmario.core.model.realtime.VolumeRealtimeEvent
import kotlinx.serialization.Serializable

/** A volume-only SignalR update for clients that subscribe to the Volume topic. */
@Serializable
data class VolumeRealtimeEventDto(
    val guildId: String,
    val eventName: String,
    val volumePercent: Int? = null,
    val version: Long,
    val reset: Boolean = false,
    val originOperationId: String? = null
) {
    /** Preserves null for an uninitialized player. */
    fun toDomain(): VolumeRealtimeEvent {
        return VolumeRealtimeEvent(
            guildId = guildId,
            eventName = eventName,
            originOperationId = originOperationId,
            volumePercent = volumePercent,
            version = version,
            reset = reset
        )
    }
}
