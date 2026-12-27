package com.dc.melodiasmario.core.commonui.reorder

import com.dc.melodiasmario.core.model.currenttrack.Track

/**
 * Resolves the identifier shared by queue rendering
 * and drag-and-drop operations.
 */
fun Track.queueItemKey(index: Int): String {
    return queueItemId
        ?.takeIf { id -> id.isNotBlank() }
        ?.let { id -> "queued:$id" }
        ?: "$id:$index"
}
