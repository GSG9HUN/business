package com.dc.melodiasmario.feature.discovery.ui.components

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.material3.MaterialTheme
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.tooling.preview.Preview
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MText
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioTheme
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioThemeMode
import com.dc.melodiasmario.feature.discovery.generated.resources.Res
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_description
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_intro
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_overline
import org.jetbrains.compose.resources.stringResource

/** Renders the HTML design's cyan overline, headline and muted description below the mini-player. */
@Composable
internal fun DiscoveryIntro(modifier: Modifier = Modifier) {
    Column(modifier = modifier, verticalArrangement = Arrangement.spacedBy(space = 7.dp)) {
        MText(
            text = stringResource(resource = Res.string.discovery_overline).uppercase(),
            color = MaterialTheme.colorScheme.secondary,
            style = TextStyle(fontSize = 9.sp, letterSpacing = 1.4.sp, fontWeight = FontWeight.Normal),
            lineHeight = 13.sp,
            textAlign = TextAlign.Start
        )
        MText(
            text = stringResource(resource = Res.string.discovery_intro),
            color = MaterialTheme.colorScheme.onSurface,
            style = TextStyle(fontSize = 24.sp, letterSpacing = (-0.7).sp, fontWeight = FontWeight.Bold),
            lineHeight = 28.8.sp,
            textAlign = TextAlign.Start
        )
        MText(
            text = stringResource(resource = Res.string.discovery_description),
            color = MaterialTheme.colorScheme.onSurfaceVariant,
            fontSize = 11.sp,
            lineHeight = 16.5.sp,
            textAlign = TextAlign.Start
        )
    }
}

@Preview(showBackground = true)
@Composable
private fun DiscoveryIntroPreview() {
    MelodiasMarioTheme(themeMode = MelodiasMarioThemeMode.Dark) {
        DiscoveryIntro()
    }
}
