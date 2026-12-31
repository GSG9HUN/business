package com.dc.melodiasmario.core.network.realtime.dto

import com.dc.melodiasmario.core.model.realtime.RepeatModeDelta
import kotlinx.serialization.Serializable

/**
 * Represents a confirmed repeat mode change received through SignalR.
 */
@Serializable
data class RepeatModeDeltaDto(
    val guildId: String,
    val eventName: String,
    val version: Long,
    val streamVersion: Long,
    val isRepeating: Boolean,
    val isRepeatingList: Boolean,
    val originOperationId: String? = null
) {

    /** Maps the payload to an incremental repeat mode update. */
    fun toDomain(): RepeatModeDelta {
        return RepeatModeDelta(
            guildId = guildId,
            eventName = eventName,
            originOperationId = originOperationId,
            version = version,
            streamVersion = streamVersion,
            isRepeating = isRepeating,
            isRepeatingList = isRepeatingList
        )
    }
}
