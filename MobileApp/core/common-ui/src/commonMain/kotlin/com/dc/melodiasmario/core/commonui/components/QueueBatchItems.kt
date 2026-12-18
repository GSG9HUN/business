package com.dc.melodiasmario.core.commonui.components

import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.lazy.LazyItemScope
import androidx.compose.foundation.lazy.LazyListScope
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Surface
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.alpha
import androidx.compose.ui.unit.dp
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MText
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.Res
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.queue_batch_label
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.queue_state_playing
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.queue_state_played
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.queue_state_skipped
import com.dc.melodiasmario.core.model.currenttrack.QueueTrackState
import com.dc.melodiasmario.core.model.currenttrack.Track
import org.jetbrains.compose.resources.stringResource

/**
 * Adds read-only batch history while preserving the indices and keys of editable waiting tracks.
 *
 * [key] and [itemContent] receive zero-based indices into [items], excluding history rows.
 */
fun LazyListScope.queueBatchItems(
    items: List<Track>,
    displayTracks: List<Track>,
    key: (index: Int, track: Track) -> Any,
    itemContent: @Composable LazyItemScope.(index: Int, track: Track) -> Unit
) {
    val batchIds = (displayTracks + items).mapNotNull { track -> track.batchId }
        .distinct()
    val history = displayTracks
        .filter { track ->
            QueueTrackState.from(track.queueState) in setOf(
                QueueTrackState.Playing,
                QueueTrackState.Played,
                QueueTrackState.Skipped
            )
        }
        .groupBy { track -> track.batchId }
    val emittedHistory = mutableSetOf<String?>()
    var previousBatch: String? = null

    fun header(batchId: String?, sectionKey: String) {

        if (batchId == null) {
            return
        }

        item(key = sectionKey) {
            MText(
                text = stringResource(resource = Res.string.queue_batch_label, batchIds.indexOf(element = batchId) + 1),
                modifier = Modifier.padding(vertical = 8.dp)
            )
        }
    }

    fun historyRows(batchId: String?) {
        history[batchId].orEmpty()
            .sortedBy { track -> track.batchPosition }
            .forEach { track ->
                item(key = "history:${track.queueItemId}") {
                    MTrackHistoryRow(track = track)
                }
            }
    }

    items.forEachIndexed { index, track ->

        if (index == 0 || track.batchId != previousBatch) {
            header(batchId = track.batchId, sectionKey = "batch:$index:${track.batchId}")
        }

        if (emittedHistory.add(track.batchId)) {
            historyRows(batchId = track.batchId)
        }

        item(key = key(index, track)) { itemContent(index, track) }
        previousBatch = track.batchId
    }
    history.keys.filterNot { batchId -> batchId in emittedHistory }
        .forEach { batchId ->
            header(batchId = batchId, sectionKey = "history-batch:$batchId")
            historyRows(batchId = batchId)
        }
}
