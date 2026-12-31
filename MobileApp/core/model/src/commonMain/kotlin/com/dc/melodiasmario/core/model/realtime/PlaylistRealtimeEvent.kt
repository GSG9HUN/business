package com.dc.melodiasmario.core.model.realtime

/** Identifies a playlist affected by a committed mutation. */
data class PlaylistRealtimeEvent(
    override val guildId: String,
    override val eventName: String,
    val playlistId: String,
    val version: Long,
    override val originOperationId: String? = null
) : RealtimeEvent
