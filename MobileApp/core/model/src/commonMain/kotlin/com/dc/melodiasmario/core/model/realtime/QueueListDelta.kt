package com.dc.melodiasmario.core.model.realtime

import com.dc.melodiasmario.core.model.currenttrack.Track

/** Complete occurrence order and only the rows whose content changed. */
data class QueueListDelta(
    val order: List<String>,
    val upserts: List<Track>
)
