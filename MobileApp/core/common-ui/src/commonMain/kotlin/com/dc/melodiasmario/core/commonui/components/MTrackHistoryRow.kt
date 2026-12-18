package com.dc.melodiasmario.core.commonui.components

import androidx.compose.material3.MaterialTheme
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import com.dc.melodiasmario.core.model.currenttrack.Track
import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.Icon
import androidx.compose.material3.Surface
import androidx.compose.ui.Alignment
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MText
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.Res
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.ic_queue_played
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.ic_queue_playing
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.ic_queue_skipped
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.queue_state_played
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.queue_state_playing
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.queue_state_skipped
import com.dc.melodiasmario.core.model.currenttrack.QueueTrackState
import com.dc.melodiasmario.core.presentation.formatter.toDurationLabel
import org.jetbrains.compose.resources.painterResource
import org.jetbrains.compose.resources.stringResource

@Composable
fun MTrackHistoryRow(
    track: Track,
    modifier: Modifier = Modifier
) {
    val state = QueueTrackState.from(track.queueState)
    val playing = state == QueueTrackState.Playing
    val colors = MaterialTheme.colorScheme

    val stateLabel = when (state) {
        QueueTrackState.Playing -> Res.string.queue_state_playing
        QueueTrackState.Played -> Res.string.queue_state_played
        QueueTrackState.Skipped -> Res.string.queue_state_skipped
        else -> return
    }

    val accentColor = colors.primary.takeIf {
        playing
    } ?: colors.onSurfaceVariant

    Surface(
        modifier = modifier.fillMaxWidth(),
        shape = RoundedCornerShape(size = 12.dp),
        color = colors.primaryContainer.copy(alpha = 0.25f)
            .takeIf { playing } ?: colors.surface,
        border = BorderStroke(
            width = 1.dp,
            color = colors.primary.takeIf {
                playing
            } ?: colors.outline
        )
    ) {
        MTrackRowContent(
            title = track.title,
            artist = track.artist,
            durationSeconds = track.durationSeconds,
            thumbnailUrl = track.thumbnailUrl,
            showDurationInSubtitle = false,
            titleColor = colors.onSurface.takeIf {
                playing
            } ?: colors.onSurfaceVariant,
            leadingContent = {
                TrackStateIcon(
                    state = state,
                    color = accentColor
                )
            },
            trailingContent = {
                Column(
                    horizontalAlignment = Alignment.End,
                    verticalArrangement = Arrangement.spacedBy(4.dp)
                ) {
                    MText(
                        text = track.durationSeconds.toDurationLabel(),
                        color = accentColor,
                        fontSize = 12.sp
                    )

                    MText(
                        text = stringResource(stateLabel),
                        color = accentColor,
                        fontSize = 11.sp
                    )
                }
            }
        )
    }
}


@Composable
private fun TrackStateIcon(
    state: QueueTrackState,
    color: Color
) {
    val icon = when (state) {
        QueueTrackState.Playing -> Res.drawable.ic_queue_playing
        QueueTrackState.Played -> Res.drawable.ic_queue_played
        QueueTrackState.Skipped -> Res.drawable.ic_queue_skipped
        else -> return
    }

    Icon(
        painter = painterResource(resource = icon),
        contentDescription = null,
        modifier = Modifier.size(18.dp),
        tint = color
    )
}
