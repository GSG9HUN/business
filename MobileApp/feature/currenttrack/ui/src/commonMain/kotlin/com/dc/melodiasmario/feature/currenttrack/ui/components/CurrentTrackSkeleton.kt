package com.dc.melodiasmario.feature.currenttrack.ui.components

import androidx.compose.animation.core.LinearEasing
import androidx.compose.animation.core.RepeatMode
import androidx.compose.animation.core.animateFloat
import androidx.compose.animation.core.infiniteRepeatable
import androidx.compose.animation.core.rememberInfiniteTransition
import androidx.compose.animation.core.tween
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Surface
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.semantics.clearAndSetSemantics
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.tooling.preview.Preview
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import com.dc.melodiasmario.feature.currenttrack.generated.resources.Res
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_loading
import org.jetbrains.compose.resources.stringResource

/**
 * Displays the loading layout of the current track screen.
 */
@Composable
internal fun CurrentTrackSkeleton(modifier: Modifier = Modifier) {
    val brush = rememberSkeletonBrush()
    val loadingDescription = stringResource(resource = Res.string.currenttrack_loading)

    LazyColumn(
        modifier = modifier
            .fillMaxSize()
            .clearAndSetSemantics { contentDescription = loadingDescription },
        userScrollEnabled = false,
        verticalArrangement = Arrangement.spacedBy(space = 12.dp)
    ) {
        item {
            Surface(
                modifier = Modifier.fillMaxWidth(),
                shape = RoundedCornerShape(size = 18.dp),
                color = MaterialTheme.colorScheme.surface
            ) {
                Column(
                    modifier = Modifier.padding(all = 12.dp),
                    horizontalAlignment = Alignment.CenterHorizontally,
                    verticalArrangement = Arrangement.spacedBy(space = 14.dp)
                ) {
                    SkeletonBlock(
                        brush = brush,
                        modifier = Modifier
                            .fillMaxWidth()
                            .height(height = 238.dp),
                        cornerRadius = 14.dp
                    )

                    SkeletonBlock(
                        brush = brush,
                        modifier = Modifier
                            .fillMaxWidth(fraction = 0.62f)
                            .height(height = 24.dp)
                    )

                    SkeletonBlock(
                        brush = brush,
                        modifier = Modifier
                            .fillMaxWidth(fraction = 0.82f)
                            .height(height = 14.dp)
                    )

                    SkeletonBlock(
                        brush = brush,
                        modifier = Modifier
                            .fillMaxWidth(fraction = 0.48f)
                            .height(height = 14.dp)
                    )

                    SkeletonBlock(
                        brush = brush,
                        modifier = Modifier
                            .fillMaxWidth()
                            .height(height = 48.dp),
                        cornerRadius = 14.dp
                    )
                }
            }
        }

        item {
            Row(
                modifier = Modifier.fillMaxWidth(),
                horizontalArrangement = Arrangement.spacedBy(space = 8.dp)
            ) {
                repeat(times = 2) {
                    SkeletonBlock(
                        brush = brush,
                        modifier = Modifier
                            .weight(weight = 1f)
                            .height(height = 48.dp),
                        cornerRadius = 13.dp
                    )
                }
            }
        }

        item {
            SkeletonBlock(
                brush = brush,
                modifier = Modifier
                    .fillMaxWidth(fraction = 0.35f)
                    .height(height = 16.dp)
            )
        }

        items(count = 4) {
            SkeletonTrackRow(brush = brush)
        }
    }
}

/**
 * Creates one shared shimmer animation for all loading elements.
 */
@Composable
private fun rememberSkeletonBrush(): Brush {
    val transition = rememberInfiniteTransition(
        label = "CurrentTrackSkeleton"
    )

    val offset by transition.animateFloat(
        initialValue = -600f,
        targetValue = 1800f,
        animationSpec = infiniteRepeatable(
            animation = tween(
                durationMillis = 1400,
                easing = LinearEasing
            ),
            repeatMode = RepeatMode.Restart
        ),
        label = "SkeletonOffset"
    )

    val color = MaterialTheme.colorScheme.onSurface

    return Brush.linearGradient(
        colors = listOf(
            color.copy(alpha = 0.05f),
            color.copy(alpha = 0.13f),
            color.copy(alpha = 0.05f)
        ),
        start = Offset(
            x = offset - 400f,
            y = 0f
        ),
        end = Offset(
            x = offset,
            y = 400f
        )
    )
}

/**
 * Displays a single loading placeholder.
 */
@Composable
private fun SkeletonBlock(
    brush: Brush,
    modifier: Modifier = Modifier,
    cornerRadius: Dp = 8.dp
) {
    Box(
        modifier = modifier
            .clip(shape = RoundedCornerShape(size = cornerRadius))
            .background(brush = brush)
    )
}

/**
 * Displays the loading state of a queued track.
 */
@Composable
private fun SkeletonTrackRow(brush: Brush) {
    Row(
        modifier = Modifier
            .fillMaxWidth()
            .padding(vertical = 4.dp),
        horizontalArrangement = Arrangement.spacedBy(space = 12.dp),
        verticalAlignment = Alignment.CenterVertically
    ) {
        SkeletonBlock(
            brush = brush,
            modifier = Modifier.size(size = 52.dp)
        )

        Column(
            modifier = Modifier.weight(weight = 1f),
            verticalArrangement = Arrangement.spacedBy(space = 8.dp)
        ) {
            SkeletonBlock(
                brush = brush,
                modifier = Modifier
                    .fillMaxWidth(fraction = 0.75f)
                    .height(height = 16.dp)
            )

            SkeletonBlock(
                brush = brush,
                modifier = Modifier
                    .fillMaxWidth(fraction = 0.5f)
                    .height(height = 12.dp)
            )
        }

        SkeletonBlock(
            brush = brush,
            modifier = Modifier
                .size(width = 36.dp, height = 14.dp)
        )
    }
}

@Preview
@Composable
fun CurrentTrackSkeletonPreview() {
    CurrentTrackSkeleton()
}
