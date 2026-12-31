package com.dc.melodiasmario.core.model.realtime

/**
 * Represents an incremental update for one playback attempt.
 */
data class PlaybackStateDelta(
    override val guildId: String,
    override val eventName: String,
    override val version: Long,
    val streamVersion: Long,
    val playbackOperationId: String,
    val isPaused: Boolean,
    val positionSeconds: Int,
    val positionUpdatedAtUtc: String,
    override val reset: Boolean = false,
    override val originOperationId: String? = null
) : VersionedRealtimeEvent
