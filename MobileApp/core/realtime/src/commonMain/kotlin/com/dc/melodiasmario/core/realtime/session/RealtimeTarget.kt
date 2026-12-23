package com.dc.melodiasmario.core.realtime.session

import com.dc.melodiasmario.core.model.realtime.RealtimeTopic

/**
 * Identifies the realtime connection required by a session.
 */
internal data class RealtimeTarget(
    val guildId: String?,
    val generation: Long,
    val topics: Set<RealtimeTopic>
)
