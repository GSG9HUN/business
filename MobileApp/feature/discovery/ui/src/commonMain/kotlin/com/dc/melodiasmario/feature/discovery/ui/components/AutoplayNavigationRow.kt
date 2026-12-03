package com.dc.melodiasmario.feature.discovery.ui.components

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Surface
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.tooling.preview.Preview
import androidx.compose.ui.unit.dp
import com.dc.melodiasmario.core.commonui.designsystem.components.settings.MSettingRow
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioTheme
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioThemeMode
import com.dc.melodiasmario.feature.discovery.generated.resources.Res
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_autoplay
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_autoplay_description
import com.dc.melodiasmario.feature.discovery.generated.resources.ic_discovery_autoplay
import org.jetbrains.compose.resources.stringResource

/** Displays the autoplay footer with a leading icon, central labels and trailing arrow; opens the current guild's server settings. */
@Composable
internal fun AutoplayNavigationRow(
    onClick: () -> Unit,
    modifier: Modifier = Modifier
) {
    Surface(
        modifier = modifier,
        shape = RoundedCornerShape(size = 13.dp),
        color = MaterialTheme.colorScheme.surfaceContainer,
        border = BorderStroke(width = 1.dp, color = MaterialTheme.colorScheme.outlineVariant)
    ) {
        MSettingRow(
            icon = Res.drawable.ic_discovery_autoplay,
            onClick = onClick,
            iconTint = MaterialTheme.colorScheme.secondary,
            title = stringResource(resource = Res.string.discovery_autoplay),
            subtitle = stringResource(resource = Res.string.discovery_autoplay_description),
            modifier = Modifier.padding(horizontal = 14.dp)
        )
    }
}

@Preview(showBackground = true)
@Composable
private fun AutoplayNavigationRowPreview() {
    MelodiasMarioTheme(themeMode = MelodiasMarioThemeMode.Dark) {
        AutoplayNavigationRow(onClick = {})
    }
}
