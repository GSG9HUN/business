package com.dc.melodiasmario.feature.discovery.ui.components

import androidx.compose.foundation.clickable
import androidx.compose.foundation.interaction.DragInteraction
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.LazyListState
import androidx.compose.foundation.lazy.itemsIndexed
import androidx.compose.material3.Button
import androidx.compose.material3.LocalContentColor
import androidx.compose.material3.MaterialTheme
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.runtime.snapshotFlow
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.semantics.selected
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MText
import com.dc.melodiasmario.core.model.currenttrack.Track
import com.dc.melodiasmario.core.model.discovery.TimedLyricLine
import com.dc.melodiasmario.feature.discovery.generated.resources.Res
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_follow_lyrics
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_lyrics
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_seek_to_lyric
import com.dc.melodiasmario.feature.discovery.presentation.DiscoveryEvent
import com.dc.melodiasmario.feature.discovery.presentation.LyricsPlayback
import kotlinx.coroutines.flow.first
import org.jetbrains.compose.resources.stringResource

/** Follows playback until a drag, keeping the active line highlighted during manual browsing. */
@Composable
internal fun SynchronizedLyrics(
    lines: List<TimedLyricLine>,
    lyricsPlayback: LyricsPlayback,
    track: Track,
    canControlPlayback: Boolean,
    onEvent: (event: DiscoveryEvent) -> Unit,
    modifier: Modifier = Modifier
) {
    val listState = remember { LazyListState() }
    var following by remember { mutableStateOf(value = true) }
    val indices = remember(key1 = lines, key2 = lyricsPlayback) { lyricsPlayback.activeLineIndices(lines = lines) }
    val activeIndex by indices.collectAsStateWithLifecycle(initialValue = -1)
    val operationId = track.playbackOperationId?.takeIf { identity ->
        canControlPlayback && track.isSeekable && identity.isNotBlank()
    }
    val seekLabel = stringResource(resource = Res.string.discovery_seek_to_lyric)

    LaunchedEffect(key1 = listState) {
        listState.interactionSource.interactions.collect { interaction ->
            if (interaction is DragInteraction.Start) {
                following = false
            }
        }
    }

    LaunchedEffect(key1 = activeIndex, key2 = following) {
        if (following) {
            val viewportHeight = snapshotFlow { listState.layoutInfo.viewportSize.height }
                .first { height -> height > 0 }
            listState.animateScrollToItem(
                index = activeIndex.coerceAtLeast(minimumValue = 0),
                scrollOffset = -viewportHeight / 3
            )
        }
    }

    Column(modifier = modifier) {
        DiscoverySectionHeader(
            title = stringResource(resource = Res.string.discovery_lyrics),
            isLoading = false,
            onRefresh = { onEvent(DiscoveryEvent.Refresh) },
            modifier = Modifier.fillMaxWidth()
                .padding(horizontal = 16.dp)
        )
        Box(modifier = Modifier.fillMaxSize()) {
            LazyColumn(
                state = listState,
                modifier = Modifier.fillMaxSize(),
                contentPadding = PaddingValues(bottom = 80.dp)
            ) {
                itemsIndexed(items = lines, key = { _, line -> line.timestampMillis }) { index, line ->
                    val active = index == activeIndex
                    val seekModifier = if (operationId != null
                        && line.timestampMillis in 0L until track.durationSeconds * 1_000L) {
                        Modifier.clickable(onClickLabel = seekLabel) {
                            following = true
                            onEvent(
                                DiscoveryEvent.SeekToLyric(
                                    timestampMillis = line.timestampMillis,
                                    expectedPlaybackOperationId = operationId
                                )
                            )
                        }
                    } else {
                        Modifier
                    }
                    val colors = MaterialTheme.colorScheme
                    val typography = MaterialTheme.typography
                    MText(
                        text = line.text,
                        textAlign = TextAlign.Start,
                        color = if (active) colors.primary else colors.onSurfaceVariant,
                        style = typography.titleLarge,
                        lineHeight = typography.headlineSmall.lineHeight,
                        fontWeight = if (active) FontWeight.Bold else FontWeight.Medium,
                        modifier = Modifier.fillMaxWidth()
                            .semantics { selected = active }
                            .then(other = seekModifier)
                            .heightIn(min = 48.dp)
                            .padding(horizontal = 20.dp, vertical = 10.dp)
                    )
                }
            }

            if (!following) {
                Button(
                    onClick = { following = true },
                    modifier = Modifier.align(alignment = Alignment.BottomCenter)
                        .padding(bottom = 12.dp)
                ) {
                    MText(
                        text = stringResource(resource = Res.string.discovery_follow_lyrics),
                        color = LocalContentColor.current
                    )
                }
            }
        }
    }
}
