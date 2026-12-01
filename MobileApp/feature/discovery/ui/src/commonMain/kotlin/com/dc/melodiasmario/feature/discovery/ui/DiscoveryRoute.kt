package com.dc.melodiasmario.feature.discovery.ui

import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.getValue
import androidx.compose.ui.Modifier
import com.dc.melodiasmario.core.commonui.feedback.state.MToastHostState
import com.dc.melodiasmario.feature.discovery.presentation.DiscoveryEvent
import com.dc.melodiasmario.feature.discovery.presentation.DiscoveryViewModel
import kotlinx.coroutines.flow.collectLatest
import org.koin.compose.viewmodel.koinViewModel

/** Connects destination lifecycle and navigation to discovery state. */
@Composable
fun DiscoveryRoute(
    guildId: String,
    onBack: () -> Unit,
    toastHostState: MToastHostState,
    modifier: Modifier = Modifier,
    discoveryViewModel: DiscoveryViewModel = koinViewModel()
) {
    val uiState by discoveryViewModel.uiState.collectAsState()
    val playbackState by discoveryViewModel.playbackState.collectAsState()
    val effectMessages = discoveryEffectMessages()

    LaunchedEffect(key1 = discoveryViewModel, key2 = effectMessages) {
        discoveryViewModel.effect.collectLatest { effect ->
            effectMessages.toastDataFor(effect = effect)?.let { toast -> toastHostState.showToast(toast = toast) }
        }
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
