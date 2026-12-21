package com.dc.melodiasmario.feature.audioeffect.ui

import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.getValue
import androidx.compose.ui.Modifier
import androidx.lifecycle.compose.LifecycleStartEffect
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.dc.melodiasmario.core.commonui.feedback.state.MToastHostState
import com.dc.melodiasmario.feature.audioeffect.presentation.AudioEffectsEffect
import com.dc.melodiasmario.feature.audioeffect.presentation.AudioEffectsEvent
import com.dc.melodiasmario.feature.audioeffect.presentation.AudioEffectsViewModel
import org.koin.compose.viewmodel.koinViewModel
import androidx.navigationevent.NavigationEventInfo
import androidx.navigationevent.compose.NavigationEventHandler
import androidx.navigationevent.compose.rememberNavigationEventState
import com.dc.melodiasmario.feature.audioeffect.presentation.model.AudioEffectsTab

/** Connects a guild-scoped editor to its ViewModel and terminal feedback for a Navigation3 destination. */
@Composable
fun AudioEffectsRoute(
    guildId: String,
    onBack: () -> Unit,
    onServerSettingsClicked: (guildId: String) -> Unit,
    toastHostState: MToastHostState,
    modifier: Modifier = Modifier,
    audioEffectsViewModel: AudioEffectsViewModel = koinViewModel()
) {
    val uiState by audioEffectsViewModel.uiState.collectAsStateWithLifecycle()

    val backNavigationState = rememberNavigationEventState(
        currentInfo = NavigationEventInfo.None,
        backInfo = listOf(NavigationEventInfo.None)
    )

    NavigationEventHandler(
        state = backNavigationState,
        isBackEnabled = uiState.tab != AudioEffectsTab.Basic,
        isForwardEnabled = false,
        onBackCompleted = {
            audioEffectsViewModel.onEvent(
                event = AudioEffectsEvent.BackClicked
            )
        }
    )

    val effectMessages = audioEffectsEffectMessages()

    LaunchedEffect(key1 = guildId, key2 = audioEffectsViewModel) {
        audioEffectsViewModel.onEvent(event = AudioEffectsEvent.LoadAudioEffects(guildId = guildId))
    }

    LifecycleStartEffect(key1 = audioEffectsViewModel, key2 = guildId) {
        audioEffectsViewModel.setScreenVisible(guildId = guildId, visible = true)

        onStopOrDispose {
            audioEffectsViewModel.setScreenVisible(guildId = guildId, visible = false)
        }
    }

    LaunchedEffect(key1 = audioEffectsViewModel) {
        audioEffectsViewModel.effect.collect { effect ->
            when (effect) {
                is AudioEffectsEffect.Navigation -> {
                    when (effect) {
                        AudioEffectsEffect.Navigation.ServerSettings -> onServerSettingsClicked(guildId)
                        AudioEffectsEffect.Navigation.Back -> onBack()
                    }
                }

                is AudioEffectsEffect.Message -> {
                    toastHostState.showToast(
                        toast = effectMessages.toastDataFor(effect = effect)
                    )
                }
            }
        }
    }

    AudioEffectsScreen(
        uiState = uiState,
        onEvent = audioEffectsViewModel::onEvent,
        modifier = modifier
    )
}
