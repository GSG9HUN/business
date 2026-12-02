package com.dc.melodiasmario.core.commonui.designsystem.components.settings

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.MaterialTheme
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.alpha
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.tooling.preview.Preview
import androidx.compose.ui.unit.dp
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MText
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.Res
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.ic_profile_haptics
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioTheme
import com.dc.melodiasmario.core.commonui.designsystem.theme.MmSurfacePreviewColor
import org.jetbrains.compose.resources.DrawableResource
import org.jetbrains.compose.resources.painterResource

/**
 * Respects enabled state for read-only and pending operations.
 * Renders toggle row from the supplied parameters and forwards interaction callbacks.
 * @param iconTint Semantic color of the leading settings icon; defaults preserve existing callers.
 */
@Composable
fun MToggleRow(
    icon: DrawableResource,
    title: String,
    subtitle: String,
    checked: Boolean,
    onCheckedChange: (checked: Boolean) -> Unit,
    modifier: Modifier = Modifier,
    enabled: Boolean = true,
    iconTint: Color = MaterialTheme.colorScheme.onSurface
) {

    Row(
        modifier = modifier.fillMaxWidth()
            .alpha(alpha = if (enabled) 1f else .6f)
            .padding(vertical = 12.dp),
        verticalAlignment = Alignment.CenterVertically,
        horizontalArrangement = Arrangement.spacedBy(space = 14.dp)
    ) {
        MSettingsIconBox(
            painter = painterResource(resource = icon),
            iconTint = iconTint
        )

        Column(
            modifier = Modifier.weight(weight = 1f)
        ) {
            MText(
                text = title,
                color = MaterialTheme.colorScheme.onSurface,
                fontWeight = FontWeight.Bold,
                textAlign = TextAlign.Start
            )
            MText(
                text = subtitle,
                color = MaterialTheme.colorScheme.onSurfaceVariant,
                textAlign = TextAlign.Start
            )
        }

        MSwitchButton(
            checked = checked,
            onCheckedChange = onCheckedChange,
            enabled = enabled
        )
    }

    HorizontalDivider(
        thickness = 1.dp,
        color = MaterialTheme.colorScheme.outlineVariant
    )
}

@Preview(showBackground = true, backgroundColor = MmSurfacePreviewColor)
@Composable
private fun MToggleRowPreview() {
    MelodiasMarioTheme {
        MToggleRow(
            modifier = Modifier.padding(horizontal = 16.dp),
            icon = Res.drawable.ic_profile_haptics,
            title = "Haptics",
            subtitle = "Use subtle feedback for controls",
            checked = true,
            onCheckedChange = {}
        )
    }
}
