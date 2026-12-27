package com.dc.melodiasmario.core.network.realtime.dto

import com.dc.melodiasmario.core.model.realtime.QueueRevision
import kotlinx.serialization.Serializable

/**
 * Carries the queue revision published by the gateway.
 */
@Serializable
data class QueueRevisionDto(val guildId: String, val streamVersion: Long) {

    /** Maps the transport payload to its domain representation. */
    fun toDomain(): QueueRevision {
        return QueueRevision(
            guildId = guildId,
            streamVersion = streamVersion
        )
    }
}
