package com.dc.melodiasmario.core.model.realtime

/**
 * Defines the interactions handled by audio effects realtime presentation logic.
 * @property guildId Identifier of the guild owning this value.
 * @property eventName Event name.
 * @property updatedAtUtc Updated at utc.
 */
data class AudioEffectsRealtimeEvent(
    override val guildId: String,
    override val eventName: String,
    val updatedAtUtc: String,
    override val version: Long = 0L,
    override val reset: Boolean = false,
    override val originOperationId: String? = null
) : VersionedRealtimeEvent
