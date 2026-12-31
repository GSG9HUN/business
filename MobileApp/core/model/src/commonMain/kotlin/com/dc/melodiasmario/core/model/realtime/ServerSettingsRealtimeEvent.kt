package com.dc.melodiasmario.core.model.realtime

/** Indicates that the selected guild's settings require synchronization. */
data class ServerSettingsRealtimeEvent(
    override val guildId: String,
    override val eventName: String,
    val updatedAtUtc: String,
    override val version: Long = 0L,
    override val reset: Boolean = false,
    override val originOperationId: String? = null
) : VersionedRealtimeEvent
