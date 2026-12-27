package com.dc.melodiasmario.feature.currenttrack.ui.components

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.ButtonDefaults
import androidx.compose.material3.Icon
import androidx.compose.material3.LocalContentColor
import androidx.compose.material3.LocalTextStyle
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MText
import com.dc.melodiasmario.feature.currenttrack.generated.resources.Res
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_discovery
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_favorites
import com.dc.melodiasmario.feature.currenttrack.generated.resources.ic_discovery
import com.dc.melodiasmario.feature.currenttrack.generated.resources.ic_player_favorite_outline
import org.jetbrains.compose.resources.painterResource
import org.jetbrains.compose.resources.stringResource

/** Opens Discovery using the matching player shortcut style beside sound settings. */
@Composable
internal fun DiscoveryNavigationButton(
    modifier: Modifier = Modifier,
    favorites: Boolean = false,
    onClick: () -> Unit
) {
    OutlinedButton(
        onClick = onClick,
        modifier = modifier,
        shape = RoundedCornerShape(size = 13.dp),
        colors = ButtonDefaults.outlinedButtonColors(
            containerColor = MaterialTheme.colorScheme.surface,
            contentColor = MaterialTheme.colorScheme.onSurface
        ),
        border = BorderStroke(width = 1.dp, color = MaterialTheme.colorScheme.outlineVariant),
        contentPadding = PaddingValues(all = 12.dp)
    ) {
        Row(
            modifier = Modifier.fillMaxWidth(),
            horizontalArrangement = Arrangement.spacedBy(space = 8.dp),
            verticalAlignment = Alignment.CenterVertically
        ) {
            Icon(
                painter = painterResource(
                    resource = if (favorites) {
                        Res.drawable.ic_player_favorite_outline
                    } else {
                        Res.drawable.ic_discovery
                    }
                ),
                contentDescription = null,
                modifier = Modifier.size(size = 18.dp),
                tint = MaterialTheme.colorScheme.secondary
            )
            MText(
                text = stringResource(
                    resource = if (favorites) {
                        Res.string.currenttrack_favorites
                    } else {
                        Res.string.currenttrack_discovery
                    }
                ),
                color = LocalContentColor.current,
                style = LocalTextStyle.current,
                fontSize = 11.sp
            )
        }
    }
}
