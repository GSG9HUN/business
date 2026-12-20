package com.dc.melodiasmario.core.model.realtime

/** Indicates that the selected guild's settings require synchronization. */
data class ServerSettingsRealtimeEvent(
    override val guildId: String,
    override val eventName: String,
    val updatedAtUtc: String
) : RealtimeEvent
