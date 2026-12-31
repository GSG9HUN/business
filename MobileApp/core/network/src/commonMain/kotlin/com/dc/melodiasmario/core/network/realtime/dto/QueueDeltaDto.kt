package com.dc.melodiasmario.core.network.realtime.dto

import com.dc.melodiasmario.core.model.realtime.QueueDelta
import kotlinx.serialization.Serializable

/** Required fields of the QueueDelta callback. */
@Serializable
data class QueueDeltaDto(
    val guildId: String,
    val eventName: String,
    val updatedAtUtc: String,
    val version: Long,
    val streamVersion: Long,
    val tracks: QueueListDeltaDto,
    val displayTracks: QueueListDeltaDto,
    val originOperationId: String? = null
) {
    /** Maps both projections before handing the update to the session. */
    fun toDomain(): QueueDelta = QueueDelta(
        guildId = guildId,
        eventName = eventName,
        originOperationId = originOperationId,
        updatedAtUtc = updatedAtUtc,
        version = version,
        streamVersion = streamVersion,
        tracks = tracks.toDomain(),
        displayTracks = displayTracks.toDomain()
    )
}
