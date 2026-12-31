package com.dc.melodiasmario.core.model.realtime

/** Absolute volume for one guild. Null means the server has no confirmed setting. */
data class VolumeRealtimeEvent(
    override val guildId: String,
    override val eventName: String,
    val volumePercent: Int?,
    override val version: Long,
    override val reset: Boolean = false,
    override val originOperationId: String? = null
) : VersionedRealtimeEvent
