package com.dc.melodiasmario.core.network.realtime.dto

import com.dc.melodiasmario.core.model.realtime.PlaylistRealtimeEvent
import kotlinx.serialization.Serializable

/** Represents a playlist mutation notification. */
@Serializable
data class PlaylistRealtimeEventDto(
    val guildId: String,
    val eventName: String,
    val playlistId: String,
    val version: Long,
    val originOperationId: String? = null
) {

    /** Maps a playlist notification to its domain representation. */
    fun toDomain(): PlaylistRealtimeEvent {
        return PlaylistRealtimeEvent(
            guildId = guildId,
            eventName = eventName,
            originOperationId = originOperationId,
            playlistId = playlistId,
            version = version
        )
    }
}
