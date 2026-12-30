package com.dc.melodiasmario.feature.serversettings.ui

import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.material3.HorizontalDivider
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.tooling.preview.Preview
import com.dc.melodiasmario.core.commonui.components.MErrorScreen
import com.dc.melodiasmario.core.commonui.components.MLoadingScreen
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioTheme
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioThemeMode
import com.dc.melodiasmario.core.commonui.music.components.MMusicStatusSheet
import com.dc.melodiasmario.core.commonui.music.mapper.musicStatusSheetState
import com.dc.melodiasmario.core.commonui.music.model.MMusicStatusDetail
import com.dc.melodiasmario.core.commonui.topbar.SetTopBarConfig
import com.dc.melodiasmario.core.commonui.topbar.TopBarAction
import com.dc.melodiasmario.core.commonui.topbar.TopBarConfig
import com.dc.melodiasmario.core.commonui.topbar.TopBarNavigationIcon
import com.dc.melodiasmario.core.model.serversettings.ServerRole
import com.dc.melodiasmario.core.model.serversettings.ServerSettings
import com.dc.melodiasmario.feature.serversettings.generated.resources.Res
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_back
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_live
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_load_error
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_stale
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_status
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_title
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_updated
import com.dc.melodiasmario.feature.serversettings.presentation.ServerSettingsEvent
import com.dc.melodiasmario.feature.serversettings.presentation.state.ServerSettingsUiState
import com.dc.melodiasmario.feature.serversettings.ui.components.ServerSettingsContent
import org.jetbrains.compose.resources.stringResource

/** Renders guild preferences, playback status and navigation from the same confirmed screen state. */
@Composable
fun ServerSettingsScreen(
    uiState: ServerSettingsUiState,
    onEvent: (event: ServerSettingsEvent) -> Unit,
    modifier: Modifier = Modifier
) {
    val settings = uiState.settings
    val channelName = uiState.currentTrack?.guildBotStatus?.connectedVoiceChannelName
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
            uiState = uiState,
            onEvent = onEvent
        )
    }
}

@Composable
private fun ServerStatusSheet(
    settings: ServerSettings,
    uiState: ServerSettingsUiState,
    onEvent: (event: ServerSettingsEvent) -> Unit
) {
    val details = listOf(
        MMusicStatusDetail(
            label = stringResource(resource = Res.string.ss_updated),
            value = stringResource(
                resource = if (uiState.isPlaybackLive) Res.string.ss_live else Res.string.ss_stale
            )
        )
    )
    MMusicStatusSheet(
        state = musicStatusSheetState(
            currentTrack = uiState.currentTrack,
            guildName = settings.guildName,
            isConnected = uiState.isConnected,
            isRefreshing = uiState.isLoading || uiState.isCommandInFlight || uiState.isMusicStatusLoading,
            extraDetails = details,
            musicStatus = uiState.musicStatus,
            isLoading = uiState.isMusicStatusLoading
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
            onEvent = {}
        )
    }
}
