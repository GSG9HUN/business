package com.dc.melodiasmario.feature.currenttrack.ui.components

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.Canvas
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.Button
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.StrokeCap
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.tooling.preview.Preview
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.dc.melodiasmario.feature.currenttrack.generated.resources.Res
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_idle_action
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_idle_description
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_idle_title
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_join_action
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_join_description
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_join_loading
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_join_title
import com.dc.melodiasmario.feature.currenttrack.generated.resources.ic_player_headphones
import org.jetbrains.compose.resources.painterResource
import org.jetbrains.compose.resources.stringResource

/**
 * Displays the disconnected or connected idle player.
 */
@Composable
internal fun CurrentTrackPlaceholder(
    isConnectedToVoice: Boolean,
    isJoining: Boolean,
    enabled: Boolean,
    onJoinClick: () -> Unit,
    onAddMusicClick: () -> Unit,
    modifier: Modifier = Modifier
) {
    val title = stringResource(
        resource = if (isConnectedToVoice) {
            Res.string.currenttrack_idle_title
        } else {
            Res.string.currenttrack_join_title
        }
    )

    val description = stringResource(
        resource = if (isConnectedToVoice) {
            Res.string.currenttrack_idle_description
        } else {
            Res.string.currenttrack_join_description
        }
    )

    val actionText = stringResource(
        resource = when {
            isConnectedToVoice -> Res.string.currenttrack_idle_action
            isJoining -> Res.string.currenttrack_join_loading
            else -> Res.string.currenttrack_join_action
        }
    )

    Surface(
        modifier = modifier.fillMaxWidth(),
        shape = RoundedCornerShape(size = 18.dp),
        color = MaterialTheme.colorScheme.surface,
        border = BorderStroke(
            width = 1.dp,
            color = MaterialTheme.colorScheme.outlineVariant
        )
    ) {
        Column(
            modifier = Modifier.padding(all = 12.dp),
            horizontalAlignment = Alignment.CenterHorizontally,
            verticalArrangement = Arrangement.spacedBy(space = 14.dp)
        ) {
            EmptyPlayerArtwork(isConnectedToVoice = isConnectedToVoice)

            Text(
                text = title,
                style = MaterialTheme.typography.titleLarge,
                color = MaterialTheme.colorScheme.onSurface,
                fontWeight = FontWeight.Bold,
                textAlign = TextAlign.Center
            )

            Text(
                modifier = Modifier.padding(horizontal = 12.dp),
                text = description,
                style = MaterialTheme.typography.bodyMedium,
                color = MaterialTheme.colorScheme.onSurfaceVariant,
                lineHeight = 21.sp,
                textAlign = TextAlign.Center
            )

            Button(
                modifier = Modifier
                    .fillMaxWidth()
                    .height(height = 50.dp),
                enabled = enabled && !isJoining,
                shape = RoundedCornerShape(size = 14.dp),
                onClick = if (isConnectedToVoice) {
                    onAddMusicClick
                } else {
                    onJoinClick
                }
            ) {
                Row(
                    horizontalArrangement = Arrangement.spacedBy(space = 10.dp),
                    verticalAlignment = Alignment.CenterVertically
                ) {
                    if (isJoining && !isConnectedToVoice) {
                        CircularProgressIndicator(
                            modifier = Modifier.size(size = 18.dp),
                            strokeWidth = 2.dp
                        )
                    }

                    Text(
                        text = actionText,
                        fontWeight = FontWeight.SemiBold
                    )
                }
            }
        }
    }
}

/**
 * Displays the empty player illustration.
 */
@Composable
private fun EmptyPlayerArtwork(isConnectedToVoice: Boolean) {
    val accentColor = if (isConnectedToVoice) {
        MaterialTheme.colorScheme.tertiary
    } else {
        MaterialTheme.colorScheme.primary
    }

    val backgroundColor = MaterialTheme.colorScheme.surfaceVariant

    Box(
        modifier = Modifier
            .fillMaxWidth()
            .height(height = 238.dp)
            .clip(shape = RoundedCornerShape(size = 14.dp))
            .background(
                brush = Brush.radialGradient(
                    colors = listOf(
                        accentColor.copy(alpha = 0.16f),
                        backgroundColor.copy(alpha = 0.38f)
                    )
                )
            ),
        contentAlignment = Alignment.Center
    ) {
        if (isConnectedToVoice) {
            IdleVinylArtwork(accentColor = accentColor)
        } else {
            HeadphonesArtwork(accentColor = accentColor)
        }
    }
}

/**
 * Displays headphones while the bot is disconnected.
 */
@Composable
private fun HeadphonesArtwork(accentColor: Color) {
    Box(
        modifier = Modifier
            .size(size = 154.dp)
            .background(
                color = accentColor.copy(alpha = 0.07f),
                shape = CircleShape
            ),
        contentAlignment = Alignment.Center
    ) {
        Box(
            modifier = Modifier
                .size(size = 112.dp)
                .background(
                    color = accentColor.copy(alpha = 0.12f),
                    shape = CircleShape
                ),
            contentAlignment = Alignment.Center
        ) {
            Icon(
                modifier = Modifier.size(size = 64.dp),
                painter = painterResource(resource = Res.drawable.ic_player_headphones),
                contentDescription = null,
                tint = accentColor
            )
        }
    }
}

/**
 * Draws a stationary vinyl record while the bot is idle.
 */
@Composable
private fun IdleVinylArtwork(accentColor: Color) {
    val recordColor = MaterialTheme.colorScheme.surface
    val grooveColor = MaterialTheme.colorScheme.onSurface

    Canvas(modifier = Modifier.size(size = 166.dp)) {
        val radius = size.minDimension / 2f
        val center = Offset(
            x = size.width / 2f,
            y = size.height / 2f
        )

        drawCircle(
            color = accentColor.copy(alpha = 0.12f),
            radius = radius,
            center = center
        )

        drawCircle(
            color = recordColor,
            radius = radius * 0.86f,
            center = center
        )

        repeat(times = 6) { index ->
            drawCircle(
                color = grooveColor.copy(alpha = 0.10f),
                radius = radius * (0.78f - index * 0.065f),
                center = center,
                style = Stroke(width = 1.dp.toPx())
            )
        }

        drawCircle(
            color = accentColor,
            radius = radius * 0.31f,
            center = center
        )

        drawCircle(
            color = recordColor,
            radius = radius * 0.065f,
            center = center
        )

        drawLine(
            color = accentColor,
            start = Offset(
                x = size.width * 0.86f,
                y = size.height * 0.14f
            ),
            end = Offset(
                x = size.width * 0.75f,
                y = size.height * 0.54f
            ),
            strokeWidth = 4.dp.toPx(),
            cap = StrokeCap.Round
        )

        drawCircle(
            color = accentColor,
            radius = 7.dp.toPx(),
            center = Offset(
                x = size.width * 0.86f,
                y = size.height * 0.14f
            )
        )
    }
}


@Preview(name = "Disconnected", group = "CurrentTrackPlaceholder")
@Composable
private fun CurrentTrackPlaceholderDisconnectedPreview() {
    CurrentTrackPlaceholder(
        isConnectedToVoice = false,
        isJoining = false,
        enabled = true,
        onJoinClick = {},
        onAddMusicClick = {}
    )
}

@Preview(name = "Joining", group = "CurrentTrackPlaceholder")
@Composable
private fun CurrentTrackPlaceholderJoiningPreview() {
    CurrentTrackPlaceholder(
        isConnectedToVoice = false,
        isJoining = true,
        enabled = true,
        onJoinClick = {},
        onAddMusicClick = {}
    )
}

@Preview(name = "Connected idle", group = "CurrentTrackPlaceholder")
@Composable
private fun CurrentTrackPlaceholderConnectedPreview() {
    CurrentTrackPlaceholder(
        isConnectedToVoice = true,
        isJoining = false,
        enabled = true,
        onJoinClick = {},
        onAddMusicClick = {}
    )
}

@Preview(name = "Disabled", group = "CurrentTrackPlaceholder")
@Composable
private fun CurrentTrackPlaceholderDisabledPreview() {
    CurrentTrackPlaceholder(
        isConnectedToVoice = false,
        isJoining = false,
        enabled = false,
        onJoinClick = {},
        onAddMusicClick = {}
    )
}
