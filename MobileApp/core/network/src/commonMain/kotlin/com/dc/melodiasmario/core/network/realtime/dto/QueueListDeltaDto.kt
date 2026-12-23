package com.dc.melodiasmario.core.network.realtime.dto

import com.dc.melodiasmario.core.model.realtime.QueueListDelta
import com.dc.melodiasmario.core.network.queue.dto.QueueTrackDto
import kotlinx.serialization.Serializable

/** Incremental representation of a single ordered projection. */
@Serializable
data class QueueListDeltaDto(
    val order: List<String>,
    val upserts: List<QueueTrackDto>
) {
    /** Preserves occurrence IDs even when several tracks share a URL. */
    fun toDomain(): QueueListDelta = QueueListDelta(
        order = order,
        upserts = upserts.map { track -> track.toDomain() }
    )
}
