package com.dc.melodiasmario.core.model.realtime

/**
 * Represents the complete repeat configuration of a playback session.
 */
data class RepeatModeDelta(
    override val guildId: String,
    override val eventName: String,
    override val version: Long,
    val streamVersion: Long,
    val isRepeating: Boolean,
    val isRepeatingList: Boolean,
    override val reset: Boolean = false,
    override val originOperationId: String? = null
) : VersionedRealtimeEvent
