package com.dc.melodiasmario.feature.currenttrack.ui.components

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Surface
import androidx.compose.runtime.Composable
import androidx.compose.runtime.State
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.luminance
import androidx.compose.ui.semantics.clearAndSetSemantics
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.tooling.preview.Preview
import androidx.compose.ui.unit.dp
import com.dc.melodiasmario.core.commonui.components.MSkeleton
import com.dc.melodiasmario.core.commonui.components.rememberSkeletonProgress
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.Res as CommonUiRes
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.ic_bottom_now_playing
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioTheme
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioThemeMode
import com.dc.melodiasmario.feature.currenttrack.generated.resources.Res
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_loading
import org.jetbrains.compose.resources.painterResource
import org.jetbrains.compose.resources.stringResource

/**
 * Displays the loading layout of the current track screen.
 */
@Composable
internal fun CurrentTrackSkeleton(modifier: Modifier = Modifier) {
    val progress = rememberSkeletonProgress()

    val loadingDescription = stringResource(resource = Res.string.currenttrack_loading)

    LazyColumn(
        modifier = modifier
            .fillMaxSize()
            .clearAndSetSemantics { contentDescription = loadingDescription },
        userScrollEnabled = false
    ) {
        item { NowPlayingCardSkeleton(progress = progress) }

        item {
            Spacer(modifier = Modifier.height(height = 12.dp))

            PlayerShortcutsSkeleton(progress = progress)
        }

        item {
            Spacer(modifier = Modifier.height(height = 23.dp))

            MSkeleton(
                progress = progress,
                modifier = Modifier
                    .padding(start = 4.dp)
                    .width(width = 96.dp)
                    .height(height = 14.dp)
            )

            Spacer(modifier = Modifier.height(height = 10.dp))

            QueueEmptySkeleton(progress = progress)
        }
    }
}

/**
 * Displays the loading state of the main playback card.
 */
@Composable
private fun NowPlayingCardSkeleton(progress: State<Float>) {
    val colors = MaterialTheme.colorScheme

    Surface(
        modifier = Modifier.fillMaxWidth(),
        shape = RoundedCornerShape(size = 18.dp),
        color = colors.surfaceContainer,
        border = BorderStroke(
            width = 1.dp,
            color = colors.outlineVariant
        )
    ) {
        Column(
            modifier = Modifier.padding(
                start = 12.dp,
                top = 12.dp,
                end = 12.dp,
                bottom = 16.dp
            ),
            horizontalAlignment = Alignment.CenterHorizontally
        ) {
            PlayerArtworkSkeleton(progress = progress)

            Spacer(modifier = Modifier.height(height = 22.dp))

            MSkeleton(
                progress = progress,
                modifier = Modifier
                    .fillMaxWidth(fraction = 0.54f)
                    .height(height = 19.dp)
            )

            Spacer(modifier = Modifier.height(height = 15.dp))

            MSkeleton(
                progress = progress,
                modifier = Modifier
                    .fillMaxWidth(fraction = 0.83f)
                    .height(height = 12.dp)
            )

            Spacer(modifier = Modifier.height(height = 7.dp))

            MSkeleton(
                progress = progress,
                modifier = Modifier
                    .fillMaxWidth(fraction = 0.61f)
                    .height(height = 12.dp)
            )

            Spacer(modifier = Modifier.height(height = 21.dp))

            MSkeleton(
                progress = progress,
                modifier = Modifier
                    .fillMaxWidth(fraction = 0.97f)
                    .height(height = 48.dp),
                cornerRadius = 14.dp
            )
        }
    }
}

/**
 * Displays the loading artwork with a centered music icon.
 */
@Composable
private fun PlayerArtworkSkeleton(progress: State<Float>) {
    val isDark = MaterialTheme.colorScheme.surface.luminance() < 0.5f

    MSkeleton(
        progress = progress,
        modifier = Modifier
            .fillMaxWidth()
            .height(height = 238.dp),
        cornerRadius = 12.dp,
        containerColor = if (isDark) {
            Color(0xFF252E42)
        } else {
            Color(0xFFE7EBF3)
        }
    ) {
        Icon(
            modifier = Modifier
                .align(alignment = Alignment.Center)
                .size(size = 64.dp),
            painter = painterResource(resource = CommonUiRes.drawable.ic_bottom_now_playing),
            contentDescription = null,
            tint = if (isDark) {
                Color(0xFF475370)
            } else {
                Color(0xFFB3BED2)
            }
        )
    }
}

/**
 * Displays the loading state of both navigation shortcuts.
 */
@Composable
private fun PlayerShortcutsSkeleton(progress: State<Float>) {
    Row(
        modifier = Modifier.fillMaxWidth(),
        horizontalArrangement = Arrangement.spacedBy(space = 8.dp)
    ) {
        ShortcutSkeleton(
            modifier = Modifier.weight(weight = 1f),
            progress = progress,
            textWidth = 0.70f
        )

        ShortcutSkeleton(
            modifier = Modifier.weight(weight = 1f),
            progress = progress,
            textWidth = 0.65f
        )
    }
}

/**
 * Displays a navigation shortcut placeholder.
 */
@Composable
private fun ShortcutSkeleton(
    progress: State<Float>,
    textWidth: Float,
    modifier: Modifier = Modifier
) {
    Surface(
        modifier = modifier.height(height = 50.dp),
        color = MaterialTheme.colorScheme.surface,
        shape = RoundedCornerShape(size = 13.dp),
        border = BorderStroke(
            width = 1.dp,
            color = MaterialTheme.colorScheme.outlineVariant
        )
    ) {
        Box(
            modifier = Modifier.padding(horizontal = 13.dp),
            contentAlignment = Alignment.CenterStart
        ) {
            MSkeleton(
                progress = progress,
                modifier = Modifier
                    .fillMaxWidth(fraction = textWidth)
                    .height(height = 13.dp)
            )
        }
    }
}

/**
 * Displays the loading state of the queue summary.
 */
@Composable
private fun QueueEmptySkeleton(progress: State<Float>) {
    Surface(
        modifier = Modifier.fillMaxWidth(),
        shape = RoundedCornerShape(size = 12.dp),
        color = MaterialTheme.colorScheme.surface,
        border = BorderStroke(
            width = 1.dp,
            color = MaterialTheme.colorScheme.outlineVariant
        )
    ) {
        Row(
            modifier = Modifier.padding(
                horizontal = 12.dp,
                vertical = 14.dp
            ),
            verticalAlignment = Alignment.CenterVertically,
            horizontalArrangement = Arrangement.spacedBy(space = 11.dp)
        ) {
            MSkeleton(
                progress = progress,
                modifier = Modifier.size(size = 24.dp),
                cornerRadius = 7.dp
            )

            MSkeleton(
                progress = progress,
                modifier = Modifier
                    .fillMaxWidth(fraction = 0.75f)
                    .height(height = 12.dp)
            )
        }
    }
}

@Preview(
    name = "Current track skeleton - Dark",
    showBackground = true,
    backgroundColor = 0xFF10131B,
    widthDp = 390,
    heightDp = 720
)
@Composable
private fun CurrentTrackSkeletonDarkPreview() {
    MelodiasMarioTheme(themeMode = MelodiasMarioThemeMode.Dark) {
        CurrentTrackSkeleton(
            modifier = Modifier.padding(all = 12.dp)
        )
    }
}

@Preview(
    name = "Current track skeleton - Light",
    showBackground = true,
    backgroundColor = 0xFFF8FAFD,
    widthDp = 390,
    heightDp = 720
)
@Composable
private fun CurrentTrackSkeletonLightPreview() {
    MelodiasMarioTheme(themeMode = MelodiasMarioThemeMode.Light) {
        CurrentTrackSkeleton(
            modifier = Modifier.padding(all = 12.dp)
        )
    }
}
