package com.dc.melodiasmario.feature.serversettings.ui.components

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.LazyListState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Surface
import androidx.compose.runtime.Composable
import androidx.compose.runtime.remember
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MText
import com.dc.melodiasmario.core.commonui.designsystem.components.settings.MSettingRow
import com.dc.melodiasmario.core.commonui.designsystem.components.settings.MToggleRow
import com.dc.melodiasmario.core.model.serversettings.ServerSettings
import com.dc.melodiasmario.core.model.serversettings.ServerSettingsChange
import com.dc.melodiasmario.feature.serversettings.generated.resources.Res
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_autoplay
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_autoplay_hint
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_chevron
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_dj_hint
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_footer
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_heading
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_info
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_intro
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_manage
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_permissions
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_persistent
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_persistent_hint
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_playback
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_presence
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_readonly
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_shield
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_status
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_status_hint
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_users
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_vote
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_vote_hint
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_vote_info
import com.dc.melodiasmario.feature.serversettings.presentation.ServerSettingsEvent
import com.dc.melodiasmario.feature.serversettings.presentation.state.ServerSettingsUiState
import org.jetbrains.compose.resources.painterResource
import org.jetbrains.compose.resources.stringResource

/** Shows confirmed guild settings and forwards edits without changing the displayed values locally. */
@Composable
internal fun ServerSettingsContent(
    uiState: ServerSettingsUiState,
    settings: ServerSettings,
    onEvent: (event: ServerSettingsEvent) -> Unit
) {
    LazyColumn(
        state = remember { LazyListState() },
        modifier = Modifier.fillMaxSize()
            .padding(horizontal = 18.dp),
        verticalArrangement = Arrangement.spacedBy(space = 16.dp)
    ) {
        item {
            Column(
                modifier = Modifier.padding(top = 20.dp),
                verticalArrangement = Arrangement.spacedBy(space = 8.dp)
            ) {
                MText(text = settings.guildName, color = MaterialTheme.colorScheme.secondary)
                MText(
                    text = stringResource(resource = Res.string.ss_heading),
                    fontSize = 28.sp,
                    fontWeight = FontWeight.Bold,
                    color = MaterialTheme.colorScheme.onSurface
                )
                MText(
                    text = stringResource(resource = Res.string.ss_intro),
                    color = MaterialTheme.colorScheme.onSurfaceVariant
                )
            }
        }
        item {
            Surface(color = MaterialTheme.colorScheme.tertiaryContainer, shape = RoundedCornerShape(size = 20.dp)) {
                Row(
                    modifier = Modifier.padding(horizontal = 12.dp, vertical = 8.dp),
                    horizontalArrangement = Arrangement.spacedBy(space = 8.dp),
                    verticalAlignment = Alignment.CenterVertically
                ) {
                    Icon(
                        painter = painterResource(resource = Res.drawable.ss_shield),
                        contentDescription = null,
                        tint = MaterialTheme.colorScheme.secondary
                    )
                    MText(
                        text = stringResource(
                            resource = if (settings.canManage) Res.string.ss_manage else Res.string.ss_readonly
                        ),
                        color = MaterialTheme.colorScheme.onTertiaryContainer
                    )
                }
            }
        }

        item { SettingsSectionTitle(text = stringResource(resource = Res.string.ss_playback)) }
        item {
            SettingsCard {
                MToggleRow(
                    icon = Res.drawable.ss_presence,
                    iconTint = MaterialTheme.colorScheme.secondary,
                    title = stringResource(resource = Res.string.ss_persistent),
                    subtitle = stringResource(resource = Res.string.ss_persistent_hint),
                    checked = settings.persistent,
                    enabled = uiState.canEdit,
                    onCheckedChange = { enabled ->
                        onEvent(ServerSettingsEvent.Change(change = ServerSettingsChange.Persistent(enabled = enabled)))
                    }
                )
                MToggleRow(
                    icon = Res.drawable.ss_autoplay,
                    iconTint = MaterialTheme.colorScheme.secondary,
                    title = stringResource(resource = Res.string.ss_autoplay),
                    subtitle = stringResource(resource = Res.string.ss_autoplay_hint),
                    checked = settings.autoplay,
                    enabled = uiState.canEdit,
                    onCheckedChange = { enabled ->
                        onEvent(ServerSettingsEvent.Change(change = ServerSettingsChange.Autoplay(enabled = enabled)))
                    }
                )
            }
        }
        item { SettingsSectionTitle(text = stringResource(resource = Res.string.ss_permissions)) }
        item {
            SettingsCard {
                MToggleRow(
                    icon = Res.drawable.ss_users,
                    iconTint = MaterialTheme.colorScheme.secondary,
                    title = stringResource(resource = Res.string.ss_vote),
                    subtitle = stringResource(resource = Res.string.ss_vote_hint),
                    checked = settings.voteSkip,
                    enabled = uiState.canEdit,
                    onCheckedChange = { enabled ->
                        onEvent(ServerSettingsEvent.Change(change = ServerSettingsChange.VoteSkip(enabled = enabled)))
                    }
                )
                ServerDjRolePicker(uiState = uiState, settings = settings, onEvent = onEvent)
                MText(
                    text = stringResource(resource = Res.string.ss_dj_hint),
                    color = MaterialTheme.colorScheme.onSurfaceVariant,
                    modifier = Modifier.padding(bottom = 12.dp)
                )
            }
        }
        item {
            Surface(color = MaterialTheme.colorScheme.secondaryContainer, shape = RoundedCornerShape(size = 16.dp)) {
                Row(
                    modifier = Modifier.padding(all = 16.dp),
                    horizontalArrangement = Arrangement.spacedBy(space = 12.dp),
                    verticalAlignment = Alignment.CenterVertically
                ) {
                    Icon(
                        painter = painterResource(resource = Res.drawable.ss_users),
                        contentDescription = null,
                        tint = MaterialTheme.colorScheme.secondary
                    )
                    MText(
                        text = stringResource(resource = Res.string.ss_vote_info),
                        color = MaterialTheme.colorScheme.onSecondaryContainer,
                        modifier = Modifier.weight(weight = 1f)
                    )
                }
            }
        }
        item {
            MSettingRow(
                icon = Res.drawable.ss_info,
                iconTint = MaterialTheme.colorScheme.secondary,
                title = stringResource(resource = Res.string.ss_status),
                subtitle = stringResource(resource = Res.string.ss_status_hint),
                onClick = { onEvent(ServerSettingsEvent.ShowStatus) },
                trailingContent = {
                    Icon(
                        painter = painterResource(resource = Res.drawable.ss_chevron),
                        contentDescription = null,
                        tint = MaterialTheme.colorScheme.secondary
                    )
                }
            )
        }
        item {
            MText(
                text = stringResource(resource = Res.string.ss_footer),
                color = MaterialTheme.colorScheme.onSurfaceVariant,
                modifier = Modifier.padding(bottom = 24.dp)
            )
        }
    }
}

@Composable
private fun SettingsCard(content: @Composable () -> Unit) {
    Surface(
        modifier = Modifier.fillMaxWidth(),
        color = MaterialTheme.colorScheme.surfaceContainer,
        shape = RoundedCornerShape(size = 18.dp)
    ) {
        Column(modifier = Modifier.padding(horizontal = 16.dp)) {
            content()
        }
    }
}

@Composable
private fun SettingsSectionTitle(text: String) {
    MText(text = text, fontWeight = FontWeight.SemiBold, color = MaterialTheme.colorScheme.onSurface)
}
