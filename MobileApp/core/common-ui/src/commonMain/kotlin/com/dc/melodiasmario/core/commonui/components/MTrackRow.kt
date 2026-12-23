package com.dc.melodiasmario.core.commonui.components

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Surface
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MText
import com.dc.melodiasmario.core.presentation.formatter.toDurationLabel

/**
 * Shared track row for queue and discovery metadata with caller-owned trailing actions.
 * The root modifier is applied to the surface; title and metadata remain single-line with ellipsis.
 *
 * @param trackNumber One-based display position.
 * @param title Complete source title, retained in text semantics.
 * @param artist Source artist shown beside the formatted duration.
 * @param durationSeconds Track duration in whole seconds.
 * @param modifier Applied to the outer surface.
 * @param thumbnailUrl Optional source artwork.
 * @param trailingContent Feature-owned actions, independent of queue reordering.
 */
@Composable
fun MTrackRow(
    trackNumber: Int,
    title: String,
    artist: String,
    durationSeconds: Int,
    modifier: Modifier = Modifier,
    thumbnailUrl: String? = null,
    trailingContent: @Composable () -> Unit = {}
) {
    Surface(
        modifier = modifier.fillMaxWidth(),
        shape = RoundedCornerShape(size = 12.dp),
        color = MaterialTheme.colorScheme.surface,
        border = BorderStroke(width = 1.dp, color = MaterialTheme.colorScheme.outline)
    ) {
        MTrackRowContent(
            trackNumber = trackNumber,
            title = title,
            artist = artist,
            durationSeconds = durationSeconds,
            thumbnailUrl = thumbnailUrl,
            trailingContent = trailingContent
        )
    }
}

/** Shares the metadata layout with the reorderable queue surface without nesting surfaces. */
@Composable
fun MTrackRowContent(
    title: String,
    artist: String,
    durationSeconds: Int,
    thumbnailUrl: String?,
    modifier: Modifier = Modifier,
    trackNumber: Int? = null,
    showDurationInSubtitle: Boolean = true,
    titleColor: Color = MaterialTheme.colorScheme.onSurface,
    leadingContent: (@Composable () -> Unit)? = null,
    trailingContent: @Composable () -> Unit = {}
) {
    Row(
        modifier = modifier
            .fillMaxWidth()
            .padding(all = 12.dp),
        verticalAlignment = Alignment.CenterVertically,
        horizontalArrangement = Arrangement.spacedBy(10.dp)
    ) {
        Box(
            modifier = Modifier.width(20.dp),
            contentAlignment = Alignment.Center
        ) {
            leadingContent?.invoke() ?: trackNumber?.let {
                MText(
                    text = it.toString(),
                    color = MaterialTheme.colorScheme.onSurfaceVariant
                )
            }
        }

        MArtwork(
            modifier = Modifier.size(44.dp),
            iconSize = 22.dp,
            imageUrl = thumbnailUrl
        )

        Column(
            modifier = Modifier.weight(1f),
            verticalArrangement = Arrangement.spacedBy(4.dp)
        ) {
            MText(
                text = title,
                fontWeight = FontWeight.SemiBold,
                color = titleColor,
                maxLines = 1,
                overflow = TextOverflow.Ellipsis
            )

            MText(
                text = artist.takeUnless {
                    showDurationInSubtitle
                } ?: "$artist · ${durationSeconds.toDurationLabel()}",
                color = MaterialTheme.colorScheme.onSurfaceVariant,
                fontSize = 12.sp,
                maxLines = 1,
                overflow = TextOverflow.Ellipsis
            )
        }

        trailingContent()
    }
}
