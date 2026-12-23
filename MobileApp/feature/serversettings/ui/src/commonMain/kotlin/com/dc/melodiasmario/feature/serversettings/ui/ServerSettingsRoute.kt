package com.dc.melodiasmario.feature.serversettings.ui

import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.ui.Modifier
import androidx.lifecycle.compose.LifecycleStartEffect
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.dc.melodiasmario.core.commonui.feedback.state.MToastHostState
import com.dc.melodiasmario.core.model.playbackmonitor.CurrentPlaybackMonitorState
import com.dc.melodiasmario.feature.serversettings.presentation.ServerSettingsEffect
import com.dc.melodiasmario.feature.serversettings.presentation.ServerSettingsEvent
import com.dc.melodiasmario.feature.serversettings.presentation.ServerSettingsViewModel
import org.koin.compose.viewmodel.koinViewModel

/** Connects lifecycle, localized terminal feedback and navigation to the independent guild settings feature. */
@Composable
fun ServerSettingsRoute(
    guildId: String,
    onBack: () -> Unit,
    toastHostState: MToastHostState,
    modifier: Modifier = Modifier,
    serverSettingsViewModel: ServerSettingsViewModel = koinViewModel()
) {
    val uiState by serverSettingsViewModel.uiState.collectAsStateWithLifecycle()
    val playbackState by serverSettingsViewModel.playbackState.collectAsStateWithLifecycle()
    val effectMessages = serverSettingsEffectMessages()

    LaunchedEffect(key1 = guildId, key2 = serverSettingsViewModel) {
        serverSettingsViewModel.onEvent(event = ServerSettingsEvent.LoadServerSettings(guildId = guildId))
    }

    LifecycleStartEffect(key1 = serverSettingsViewModel) {
        serverSettingsViewModel.setScreenVisible(visible = true)

        onStopOrDispose { serverSettingsViewModel.setScreenVisible(visible = false) }
    }

    LaunchedEffect(key1 = serverSettingsViewModel, key2 = effectMessages) {
        serverSettingsViewModel.effect.collect { effect ->
            when (effect) {
                is ServerSettingsEffect.Navigation -> {
                    when (effect) {
                        ServerSettingsEffect.Navigation.Back -> onBack()
                    }
                }

                is ServerSettingsEffect.Message -> {
                    toastHostState.showToast(
                        toast = effectMessages.toastDataFor(effect = effect)
                    )
                }
            }
        }
    }

    ServerSettingsScreen(
        uiState = uiState,
        playbackState = playbackState.takeIf { playback -> playback.guildId == guildId } ?: CurrentPlaybackMonitorState(),
        onEvent = serverSettingsViewModel::onEvent,
        modifier = modifier
    )
}
