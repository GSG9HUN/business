package com.dc.melodiasmario.feature.guild.ui.components

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.tooling.preview.Preview
import androidx.compose.ui.unit.dp
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MText
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioTheme
import com.dc.melodiasmario.core.commonui.designsystem.theme.MmBackgroundPreviewColor
import com.dc.melodiasmario.feature.guild.generated.resources.Res
import com.dc.melodiasmario.feature.guild.generated.resources.guild_invite_bot
import com.dc.melodiasmario.feature.guild.generated.resources.guild_invite_open_failed
import org.jetbrains.compose.resources.stringResource

/**
 * Opens the Discord installation flow for the bot.
 *
 * @param onClick Requests opening the installation page.
 * @param modifier Modifier applied to the component.
 * @param openFailed Whether opening the installation page failed.
 */
@Composable
fun GuildInviteButton(
    onClick: () -> Unit,
    modifier: Modifier = Modifier,
    openFailed: Boolean = false
) {
    Column(
        modifier = modifier.fillMaxWidth(),
        verticalArrangement = Arrangement.spacedBy(space = 6.dp)
    ) {
        OutlinedButton(
            modifier = Modifier.fillMaxWidth().heightIn(min = 48.dp),
            onClick = onClick,
            shape = RoundedCornerShape(size = 12.dp),
            border = BorderStroke(
                width = 1.dp,
                color = MaterialTheme.colorScheme.primary
            ),
            contentPadding = PaddingValues(
                horizontal = 16.dp,
                vertical = 12.dp
            )
        ) {
            MText(
                text = stringResource(resource = Res.string.guild_invite_bot),
                color = MaterialTheme.colorScheme.primary,
                fontWeight = FontWeight.SemiBold,
                style = MaterialTheme.typography.labelLarge
            )
        }

        if (openFailed) {
            MText(
                modifier = Modifier.fillMaxWidth(),
                text = stringResource(resource = Res.string.guild_invite_open_failed),
                color = MaterialTheme.colorScheme.error,
                style = MaterialTheme.typography.bodySmall
            )
        }
    }
}

@Preview(
    showBackground = true,
    backgroundColor = MmBackgroundPreviewColor
)
@Composable
private fun GuildInviteButtonPreview() {
    MelodiasMarioTheme {
        GuildInviteButton(
            onClick = {}
        )
    }
}

@Preview(
    showBackground = true,
    backgroundColor = MmBackgroundPreviewColor
)
@Composable
private fun GuildInviteButtonErrorPreview() {
    MelodiasMarioTheme {
        GuildInviteButton(
            onClick = {},
            openFailed = true
        )
    }
}
