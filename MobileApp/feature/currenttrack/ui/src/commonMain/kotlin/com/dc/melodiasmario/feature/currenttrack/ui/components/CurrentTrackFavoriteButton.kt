package com.dc.melodiasmario.feature.currenttrack.ui.components

import androidx.compose.foundation.layout.size
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.Icon
import androidx.compose.material3.IconToggleButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.unit.dp
import com.dc.melodiasmario.feature.currenttrack.generated.resources.Res
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_favorite_remove
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_favorite_retry
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_favorite_save
import com.dc.melodiasmario.feature.currenttrack.generated.resources.ic_player_favorite
import com.dc.melodiasmario.feature.currenttrack.generated.resources.ic_player_favorite_outline
import org.jetbrains.compose.resources.painterResource
import org.jetbrains.compose.resources.stringResource

/** Renders confirmed favorite state and forwards clicks to CurrentTrack presentation. */
@Composable
internal fun CurrentTrackFavoriteButton(
    isFavorite: Boolean,
    isLoading: Boolean,
    hasError: Boolean,
    onClick: () -> Unit,
    modifier: Modifier = Modifier
) {
    val favoriteDescription = stringResource(
        resource = when {
            hasError -> Res.string.currenttrack_favorite_retry
            isFavorite -> Res.string.currenttrack_favorite_remove
            else -> Res.string.currenttrack_favorite_save
        }
    )
    IconToggleButton(
        checked = isFavorite,
        onCheckedChange = { onClick() },
        enabled = !isLoading,
        modifier = modifier.semantics { contentDescription = favoriteDescription }
    ) {
        if (isLoading) {
            CircularProgressIndicator(modifier = Modifier.size(size = 20.dp))
        } else {
            Icon(
                painter = painterResource(
                    resource = if (isFavorite) Res.drawable.ic_player_favorite else Res.drawable.ic_player_favorite_outline
                ),
                contentDescription = null,
                tint = if (isFavorite || hasError) MaterialTheme.colorScheme.error else MaterialTheme.colorScheme.onSurfaceVariant
            )
        }
    }
}
