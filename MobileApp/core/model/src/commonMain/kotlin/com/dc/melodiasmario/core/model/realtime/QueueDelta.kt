package com.dc.melodiasmario.core.model.realtime

/** Both lists belong to the same committed queue revision. */
data class QueueDelta(
    override val guildId: String,
    override val eventName: String,
    val updatedAtUtc: String,
    override val version: Long,
    val streamVersion: Long,
    val tracks: QueueListDelta,
    val displayTracks: QueueListDelta,
    override val originOperationId: String? = null
) : VersionedRealtimeEvent {
    override val reset: Boolean get() = false
}
