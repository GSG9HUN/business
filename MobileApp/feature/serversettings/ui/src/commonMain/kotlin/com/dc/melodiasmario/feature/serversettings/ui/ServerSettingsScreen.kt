package com.dc.melodiasmario.feature.serversettings.ui

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.widthIn
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.DropdownMenu
import androidx.compose.material3.DropdownMenuItem
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Surface
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.semantics.selected
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.tooling.preview.Preview
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.dc.melodiasmario.core.commonui.components.MErrorScreen
import com.dc.melodiasmario.core.commonui.components.MLoadingScreen
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MText
import com.dc.melodiasmario.core.commonui.designsystem.components.settings.MSettingRow
import com.dc.melodiasmario.core.commonui.designsystem.components.settings.MToggleRow
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioTheme
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioThemeMode
import com.dc.melodiasmario.core.commonui.music.components.MMusicStatusSheet
import com.dc.melodiasmario.core.commonui.music.mapper.musicStatusSheetState
import com.dc.melodiasmario.core.commonui.music.model.MMusicStatusDetail
import com.dc.melodiasmario.core.commonui.topbar.SetTopBarConfig
import com.dc.melodiasmario.core.commonui.topbar.TopBarAction
import com.dc.melodiasmario.core.commonui.topbar.TopBarConfig
import com.dc.melodiasmario.core.commonui.topbar.TopBarNavigationIcon
import com.dc.melodiasmario.core.model.playbackmonitor.CurrentPlaybackMonitorState
import com.dc.melodiasmario.core.model.serversettings.ServerRole
import com.dc.melodiasmario.core.model.serversettings.ServerSettings
import com.dc.melodiasmario.core.model.serversettings.ServerSettingsChange
import com.dc.melodiasmario.core.presentation.music.state.MusicStatusUiState
import com.dc.melodiasmario.feature.serversettings.generated.resources.Res
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_autoplay
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_autoplay_hint
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_back
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_chevron
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_dj
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_dj_hint
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_footer
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_heading
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_info
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_intro
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_live
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_load_error
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_manage
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_missing_role
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_none
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_permissions
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_persistent
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_persistent_hint
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_playback
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_presence
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_readonly
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_shield
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_stale
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_status
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_status_hint
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_title
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_updated
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_users
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_vote
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_vote_hint
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_vote_info
import com.dc.melodiasmario.feature.serversettings.presentation.ServerSettingsEvent
import com.dc.melodiasmario.feature.serversettings.presentation.state.ServerSettingsUiState
import org.jetbrains.compose.resources.painterResource
import org.jetbrains.compose.resources.stringResource

/** Renders the HTML guild settings structure using shared M controls and confirmed, permission-aware state. */
@Composable
fun ServerSettingsScreen(
    uiState: ServerSettingsUiState,
    playbackState: CurrentPlaybackMonitorState,
    onEvent: (event: ServerSettingsEvent) -> Unit,
    modifier: Modifier = Modifier
) {
    val settings = uiState.settings
    val channelName = playbackState.currentTrack?.guildBotStatus?.connectedVoiceChannelName
    SetTopBarConfig(
        config = TopBarConfig(
            title = stringResource(resource = Res.string.ss_title),
            subTitle = listOfNotNull(settings?.guildName, channelName)
                .filter { label -> label.isNotBlank() }
                .joinToString(separator = " · ")
                .takeIf { subtitle -> subtitle.isNotBlank() },
            actions = listOf(
                TopBarAction.Info(
                    onClick = { onEvent(ServerSettingsEvent.ShowStatus) },
                    contentDescription = stringResource(resource = Res.string.ss_status)
                )
            ),
            navigationIcon = TopBarNavigationIcon.Back(
                onClick = { onEvent(ServerSettingsEvent.BackClicked) },
                contentDescription = stringResource(resource = Res.string.ss_back)
            )
        )
    )

    Column(modifier = modifier.fillMaxSize()) {
        HorizontalDivider()

        when {
            settings == null && uiState.isLoading -> MLoadingScreen(modifier = Modifier.fillMaxSize())
            uiState.hasError -> MErrorScreen(
                errorMessage = stringResource(resource = Res.string.ss_load_error),
                onClick = { onEvent(ServerSettingsEvent.Refresh) },
                modifier = Modifier.fillMaxSize()
            )

            settings != null -> ServerSettingsContent(uiState = uiState, settings = settings, onEvent = onEvent)
        }
    }

    if (uiState.showStatus && settings != null) {
        ServerStatusSheet(
            settings = settings,
            playbackState = playbackState,
            isRefreshing = uiState.isLoading || uiState.isCommandInFlight || uiState.isMusicStatusLoading,
            musicStatus = uiState.musicStatus,
            isMusicStatusLoading = uiState.isMusicStatusLoading,
            onEvent = onEvent
        )
    }
}

@Composable
private fun ServerSettingsContent(
    uiState: ServerSettingsUiState,
    settings: ServerSettings,
    onEvent: (event: ServerSettingsEvent) -> Unit
) {
    LazyColumn(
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
                        onEvent(
                            ServerSettingsEvent.Change(
                                change = ServerSettingsChange(setting = "persistent", enabled = enabled)
                            )
                        )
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
                        onEvent(
                            ServerSettingsEvent.Change(
                                change = ServerSettingsChange(setting = "autoplay", enabled = enabled)
                            )
                        )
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
                        onEvent(
                            ServerSettingsEvent.Change(
                                change = ServerSettingsChange(setting = "voteSkip", enabled = enabled)
                            )
                        )
                    }
                )
                val roleOptions = listOf(
                    ServerRole(id = "", name = stringResource(resource = Res.string.ss_none))
                ) + settings.roles
                Box(modifier = Modifier.fillMaxWidth()) {
                    MSettingRow(
                        icon = Res.drawable.ss_shield,
                        iconTint = MaterialTheme.colorScheme.secondary,
                        title = stringResource(resource = Res.string.ss_dj),
                        subtitle = settings.roles.firstOrNull { role -> role.id == settings.djRoleId }?.name
                            ?: stringResource(
                                resource = settings.djRoleId?.let { Res.string.ss_missing_role } ?: Res.string.ss_none
                            ),
                        onClick = uiState.takeIf { settingsUiState -> settingsUiState.canEdit }
                            ?.let { { onEvent(ServerSettingsEvent.SelectRole) } },
                        trailingContent = {
                            Icon(
                                painter = painterResource(resource = Res.drawable.ss_chevron),
                                contentDescription = null,
                                tint = MaterialTheme.colorScheme.secondary
                            )
                        }
                    )
                    DropdownMenu(
                        expanded = uiState.showRolePicker && uiState.canEdit,
                        onDismissRequest = { onEvent(ServerSettingsEvent.DismissDialog) },
                        modifier = Modifier.heightIn(max = 360.dp)
                            .widthIn(min = 220.dp, max = 340.dp)
                    ) {
                        roleOptions.forEach { role ->
                            val isSelected = role.id == settings.djRoleId.orEmpty()
                            DropdownMenuItem(
                                modifier = Modifier.semantics { selected = isSelected },
                                text = {
                                    MText(
                                        text = role.name,
                                        color = if (isSelected) {
                                            MaterialTheme.colorScheme.secondary
                                        } else {
                                            MaterialTheme.colorScheme.onSurface
                                        },
                                        fontWeight = if (isSelected) FontWeight.SemiBold else FontWeight.Normal
                                    )
                                },
                                onClick = {
                                    onEvent(
                                        ServerSettingsEvent.Change(
                                            change = ServerSettingsChange(
                                                setting = "djRole",
                                                roleId = role.id.takeIf { roleId -> roleId.isNotBlank() }
                                            )
                                        )
                                    )
                                }
                            )
                        }
                    }
                }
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

@Composable
private fun ServerStatusSheet(
    settings: ServerSettings,
    playbackState: CurrentPlaybackMonitorState,
    isRefreshing: Boolean,
    musicStatus: MusicStatusUiState?,
    isMusicStatusLoading: Boolean,
    onEvent: (event: ServerSettingsEvent) -> Unit
) {
    val details = listOf(
        MMusicStatusDetail(
            label = stringResource(resource = Res.string.ss_updated),
            value = stringResource(
                resource = if (playbackState.isConnected
                    && playbackState.errorMessage == null
                    && playbackState.lastUpdatedAtMillis > 0L) {
                    Res.string.ss_live
                } else {
                    Res.string.ss_stale
                }
            )
        )
    )
    MMusicStatusSheet(
        state = musicStatusSheetState(
            currentTrack = playbackState.currentTrack,
            guildName = settings.guildName,
            isConnected = playbackState.isConnected,
            isRefreshing = isRefreshing,
            extraDetails = details,
            musicStatus = musicStatus,
            isLoading = isMusicStatusLoading
        ),
        onRefresh = { onEvent(ServerSettingsEvent.Refresh) },
        onDismiss = { onEvent(ServerSettingsEvent.DismissDialog) }
    )
}

@Preview(showBackground = true)
@Composable
private fun ServerSettingsPreview() {
    MelodiasMarioTheme(themeMode = MelodiasMarioThemeMode.Dark) {
        ServerSettingsScreen(
            uiState = ServerSettingsUiState(
                settings = ServerSettings(
                    guildName = "Melodias Lounge",
                    canManage = true,
                    persistent = true,
                    autoplay = true,
                    voteSkip = true,
                    djRoleId = "1",
                    roles = listOf(ServerRole(id = "1", name = "DJ"), ServerRole(id = "2", name = "Music Crew"))
                ),
                isLoading = false
            ),
            playbackState = CurrentPlaybackMonitorState(),
            onEvent = {}
        )
    }
}

@Preview(showBackground = true)
@Composable
private fun ServerSettingsReadOnlyPreview() {
    MelodiasMarioTheme(themeMode = MelodiasMarioThemeMode.Dark) {
        ServerSettingsScreen(
            uiState = ServerSettingsUiState(
                settings = ServerSettings(guildName = "Melodias Lounge", canManage = false), isLoading = false
            ),
            playbackState = CurrentPlaybackMonitorState(),
            onEvent = {}
        )
    }
}

@Preview(showBackground = true)
@Composable
private fun ServerSettingsPendingPreview() {
    MelodiasMarioTheme(themeMode = MelodiasMarioThemeMode.Dark) {
        ServerSettingsScreen(
            uiState = ServerSettingsUiState(
                settings = ServerSettings(guildName = "Melodias Lounge", canManage = true),
                isLoading = false,
                isCommandInFlight = true
            ),
            playbackState = CurrentPlaybackMonitorState(),
            onEvent = {}
        )
    }
}

@Preview(showBackground = true)
@Composable
private fun ServerSettingsErrorPreview() {
    MelodiasMarioTheme(themeMode = MelodiasMarioThemeMode.Dark) {
        ServerSettingsScreen(
            uiState = ServerSettingsUiState(
                isLoading = false, hasError = true
            ),
            playbackState = CurrentPlaybackMonitorState(),
            onEvent = {}
        )
    }
}
