package com.dc.melodiasmario.feature.discovery.ui

import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.ui.Modifier
import androidx.lifecycle.compose.LifecycleStartEffect
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.dc.melodiasmario.core.commonui.feedback.state.MToastHostState
import com.dc.melodiasmario.feature.discovery.presentation.DiscoveryEffect
import com.dc.melodiasmario.feature.discovery.presentation.DiscoveryEvent
import com.dc.melodiasmario.feature.discovery.presentation.DiscoveryViewModel
import org.koin.compose.viewmodel.koinViewModel

/** Connects destination lifecycle and navigation to discovery state. */
@Composable
fun DiscoveryRoute(
    guildId: String,
    onBack: () -> Unit,
    onServerSettingsClicked: (guildId: String) -> Unit,
    toastHostState: MToastHostState,
    modifier: Modifier = Modifier,
    discoveryViewModel: DiscoveryViewModel = koinViewModel()
) {
    val uiState by discoveryViewModel.uiState.collectAsStateWithLifecycle()
    val playbackState by discoveryViewModel.playbackState.collectAsStateWithLifecycle()
    val effectMessages = discoveryEffectMessages()

    LaunchedEffect(key1 = discoveryViewModel, key2 = effectMessages) {
        discoveryViewModel.effect.collect { effect ->
            when (effect) {
                is DiscoveryEffect.Navigation -> {
                    when (effect) {
                        DiscoveryEffect.Navigation.ServerSettings -> onServerSettingsClicked(guildId)
                    }
                }

                is DiscoveryEffect.Message -> {
                    toastHostState.showToast(
                        toast = effectMessages.toastDataFor(effect = effect)
                    )
                }
            }
        }
    }

    LifecycleStartEffect(key1 = discoveryViewModel) {
        discoveryViewModel.setScreenVisible(visible = true)

        onStopOrDispose { discoveryViewModel.setScreenVisible(visible = false) }
    }

    LaunchedEffect(key1 = guildId, key2 = discoveryViewModel) {
        discoveryViewModel.onEvent(event = DiscoveryEvent.LoadDiscovery(guildId = guildId))
    }

    DiscoveryScreen(
        uiState = uiState,
        onEvent = discoveryViewModel::onEvent,
        onBack = onBack,
        currentTrack = playbackState.currentTrack.takeIf { playback -> playback?.guildId == guildId },
        isConnected = playbackState.guildId == guildId && playbackState.isConnected,
        modifier = modifier
    )
}
