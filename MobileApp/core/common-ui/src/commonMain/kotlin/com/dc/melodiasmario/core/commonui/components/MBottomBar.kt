package com.dc.melodiasmario.core.commonui.components

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.navigationBarsPadding
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Surface
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.tooling.preview.Preview
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.dc.melodiasmario.core.commonui.data.BottomBarIcon
import com.dc.melodiasmario.core.commonui.data.BottomBarItem
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MText
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.Res
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.bottom_bar_now_playing
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.bottom_bar_playlists
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.bottom_bar_queue
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.bottom_bar_settings
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.ic_bottom_now_playing
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.ic_bottom_playlists
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.ic_bottom_queue
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.ic_bottom_settings
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioTheme
import com.dc.melodiasmario.core.commonui.designsystem.theme.MmSurfacePreviewColor
import org.jetbrains.compose.resources.DrawableResource
import org.jetbrains.compose.resources.painterResource
import org.jetbrains.compose.resources.stringResource

/**
 * Renders bottom navigation on a distinct theme surface with a subtle top divider.
 */
@Composable
fun MBottomBar(
    items: List<BottomBarItem>,
    modifier: Modifier = Modifier
) {
    Surface(
        modifier = modifier.fillMaxWidth(),
        color = MaterialTheme.colorScheme.surfaceContainerHigh
    ) {
        Column(
            modifier = Modifier.navigationBarsPadding()
        ) {
            HorizontalDivider(
                thickness = 1.dp,
                color = MaterialTheme.colorScheme.outlineVariant
            )
            Row(
                modifier = Modifier.fillMaxWidth()
                    .height(height = 70.dp)
                    .padding(horizontal = 8.dp, vertical = 8.dp),
                horizontalArrangement = Arrangement.spacedBy(space = 4.dp),
                verticalAlignment = Alignment.CenterVertically
            ) {
                items.forEach { item ->
                    MBottomBarItem(
                        item = item,
                        modifier = Modifier.weight(weight = 1f)
                    )
                }
            }
        }
    }
}

@Composable
private fun MBottomBarItem(
    item: BottomBarItem,
    modifier: Modifier = Modifier
) {
    val label = stringResource(resource = item.label)
    val contentColor = if (item.selected) MaterialTheme.colorScheme.onSurface else MaterialTheme.colorScheme.onSurfaceVariant
    val backgroundColor = if (item.selected) MaterialTheme.colorScheme.primary.copy(
        alpha = 0.22f
    ) else Color.Transparent

    Surface(
        modifier = modifier.height(height = 54.dp),
        shape = RoundedCornerShape(size = 16.dp),
        color = backgroundColor,
        onClick = item.onClick
    ) {
        Column(
            modifier = Modifier.fillMaxWidth()
                .padding(horizontal = 4.dp, vertical = 6.dp),
            horizontalAlignment = Alignment.CenterHorizontally,
            verticalArrangement = Arrangement.Center
        ) {
            Icon(
                painter = painterResource(resource = item.icon.drawableResource()),
                contentDescription = label,
                modifier = Modifier.size(size = 20.dp),
                tint = contentColor
            )
            MText(
                text = label,
                color = contentColor,
                fontSize = 11.sp,
                lineHeight = 13.sp,
                fontWeight = FontWeight.Bold.takeIf { item.selected }
            )
        }
    }
}

private fun BottomBarIcon.drawableResource(): DrawableResource {
    return when (this) {
        BottomBarIcon.NowPlaying -> Res.drawable.ic_bottom_now_playing
        BottomBarIcon.Queue -> Res.drawable.ic_bottom_queue
        BottomBarIcon.Playlists -> Res.drawable.ic_bottom_playlists
        BottomBarIcon.Settings -> Res.drawable.ic_bottom_settings
    }
}

@Preview(showBackground = true, backgroundColor = MmSurfacePreviewColor)
@Composable
private fun MBottomBarPreview() {
    MelodiasMarioTheme {
        MBottomBar(
            items = listOf(
                BottomBarItem(
                    id = "current_music",
                    label = Res.string.bottom_bar_now_playing,
                    icon = BottomBarIcon.NowPlaying,
                    selected = true,
                    onClick = {}
                ),
                BottomBarItem(
                    id = "queue",
                    label = Res.string.bottom_bar_queue,
                    icon = BottomBarIcon.Queue,
                    selected = false,
                    onClick = {}
                ),
                BottomBarItem(
                    id = "playlists",
                    label = Res.string.bottom_bar_playlists,
                    icon = BottomBarIcon.Playlists,
                    selected = false,
                    onClick = {}
                ),
                BottomBarItem(
                    id = "settings",
                    label = Res.string.bottom_bar_settings,
                    icon = BottomBarIcon.Settings,
                    selected = false,
                    onClick = {}
                )
            )
        )
    }
}
