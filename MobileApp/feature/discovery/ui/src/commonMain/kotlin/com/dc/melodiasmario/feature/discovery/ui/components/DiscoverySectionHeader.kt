package com.dc.melodiasmario.feature.discovery.ui.components

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.size
import androidx.compose.material3.MaterialTheme
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import com.dc.melodiasmario.core.commonui.components.MLoadingScreen
import com.dc.melodiasmario.core.commonui.designsystem.components.button.MRefreshButton
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MText
import com.dc.melodiasmario.feature.discovery.generated.resources.Res
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_refresh
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_track_count
import org.jetbrains.compose.resources.pluralStringResource
import org.jetbrains.compose.resources.stringResource

/** Displays the section label, loaded recommendation count and an accessible refresh control. */
@Composable
internal fun DiscoverySectionHeader(
    title: String,
    isLoading: Boolean,
    onRefresh: () -> Unit,
    modifier: Modifier = Modifier,
    trackCount: Int? = null
) {
    val refreshDescription = stringResource(resource = Res.string.discovery_refresh)
    Row(
        modifier = modifier,
        horizontalArrangement = Arrangement.spacedBy(space = 8.dp),
        verticalAlignment = Alignment.CenterVertically
    ) {
        MText(
            textAlign = TextAlign.Start,
            color = MaterialTheme.colorScheme.onSurface,
            text = title,
            modifier = Modifier.weight(weight = 1f),
            style = MaterialTheme.typography.labelLarge,
            fontWeight = FontWeight.SemiBold,
            maxLines = 1,
            overflow = TextOverflow.Ellipsis
        )

        if (trackCount != null) {
            MText(
                textAlign = TextAlign.Start,
                text = pluralStringResource(
                    resource = Res.plurals.discovery_track_count,
                    quantity = trackCount,
                    formatArgs = arrayOf(trackCount)
                ),
                style = MaterialTheme.typography.labelSmall,
                color = MaterialTheme.colorScheme.onSurfaceVariant,
                maxLines = 1
            )
        }

        if (isLoading) {
            MLoadingScreen(
                modifier = Modifier.size(size = 36.dp)
                    .semantics { contentDescription = refreshDescription }
            )
        } else {
            MRefreshButton(onClick = onRefresh, contentDescription = refreshDescription)
        }
    }
}
