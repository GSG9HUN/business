package com.dc.melodiasmario.feature.discovery.ui

import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.lifecycle.compose.LifecycleStartEffect
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.dc.melodiasmario.core.commonui.feedback.state.MToastHostState
import com.dc.melodiasmario.core.model.discovery.DiscoverySection
import com.dc.melodiasmario.feature.discovery.presentation.DiscoveryEffect
import com.dc.melodiasmario.feature.discovery.presentation.DiscoveryEvent
import com.dc.melodiasmario.feature.discovery.presentation.DiscoveryViewModel
import org.koin.compose.viewmodel.koinViewModel

/** Applies the requested shortcut on entry and keeps the selected section when returning from settings. */
@Composable
fun DiscoveryRoute(
    modifier: Modifier = Modifier,
    favorites: Boolean = false,
    guildId: String,
    onBack: () -> Unit,
    onServerSettingsClicked: (guildId: String) -> Unit,
    toastHostState: MToastHostState,
    discoveryViewModel: DiscoveryViewModel = koinViewModel()
) {
    val uiState by discoveryViewModel.uiState.collectAsStateWithLifecycle()
    val effectMessages = discoveryEffectMessages()

    LaunchedEffect(key1 = discoveryViewModel, key2 = effectMessages) {
        discoveryViewModel.effect.collect { effect ->
            when (effect) {
                is DiscoveryEffect.Navigation -> {
                    when (effect) {
                        DiscoveryEffect.Navigation.Back -> onBack()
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

    var hasEntered by rememberSaveable(guildId, favorites) { mutableStateOf(value = false) }

    LaunchedEffect(key1 = guildId, key2 = favorites, key3 = discoveryViewModel) {
        val initialSection = if (favorites) {
            DiscoverySection.Favorites
        } else {
            DiscoverySection.Recommendations
        }

        discoveryViewModel.onEvent(
            event = DiscoveryEvent.LoadDiscovery(
                guildId = guildId,
                initialSection = initialSection,
                restoreSection = hasEntered
            )
        )
        hasEntered = true
    }

    DiscoveryScreen(
        uiState = uiState,
        onEvent = discoveryViewModel::onEvent,
        modifier = modifier
    )
}
