package com.dc.melodiasmario.feature.currenttrack.ui

import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.ui.Modifier
import androidx.lifecycle.compose.LifecycleStartEffect
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.dc.melodiasmario.core.commonui.feedback.state.MToastHostState
import com.dc.melodiasmario.feature.currenttrack.presentation.CurrentTrackEffect
import com.dc.melodiasmario.feature.currenttrack.presentation.CurrentTrackEvent
import com.dc.melodiasmario.feature.currenttrack.presentation.CurrentTrackViewModel
import org.koin.compose.viewmodel.koinViewModel

/**
 * Connects current track presentation state and effects to its screen callbacks.
 */
@Composable
fun CurrentTrackRoute(
    modifier: Modifier = Modifier,
    currentTrackViewModel: CurrentTrackViewModel = koinViewModel(),
    guildId: String,
    onGuildClicked: () -> Unit,
    onProfileClicked: () -> Unit,
    onAudioEffectClicked: (guildId: String) -> Unit,
    onDiscoveryClicked: (guildId: String, favorites: Boolean) -> Unit,
    onServerSettingsClicked: (guildId: String) -> Unit,
    toastHostState: MToastHostState
) {
    val uiState by currentTrackViewModel.uiState.collectAsStateWithLifecycle()
    val effectMessages = currentTrackEffectMessages()

    LaunchedEffect(key1 = guildId) {
        currentTrackViewModel.onEvent(event = CurrentTrackEvent.LoadCurrentTrack(guildId = guildId))
    }

    LifecycleStartEffect(key1 = currentTrackViewModel) {
        currentTrackViewModel.setScreenVisible(visible = true)

        onStopOrDispose { currentTrackViewModel.setScreenVisible(visible = false) }
    }

    LaunchedEffect(key1 = currentTrackViewModel) {
        currentTrackViewModel.effect.collect { effect ->
            when (effect) {
                is CurrentTrackEffect.Navigation -> {
                    when (effect) {
                        is CurrentTrackEffect.Navigation.ServerSettings -> onServerSettingsClicked(effect.guildId)
                        is CurrentTrackEffect.Navigation.Discovery -> onDiscoveryClicked(effect.guildId, effect.favorites)
                        is CurrentTrackEffect.Navigation.AudioEffect -> onAudioEffectClicked(effect.guildId)
                        CurrentTrackEffect.Navigation.GuildSelector -> onGuildClicked()
                        CurrentTrackEffect.Navigation.Profile -> onProfileClicked()
                    }
                }

                is CurrentTrackEffect.Message -> {
                    toastHostState.showToast(
                        toast = effectMessages.toastDataFor(effect = effect)
                    )
                }
            }
        }
    }

    CurrentTrackScreen(
        modifier = modifier,
        uiState = uiState,
        onEvent = currentTrackViewModel::onEvent
    )
}
