package com.dc.melodiasmario.feature.audioeffect.presentation.observer

import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveGuildRealtimeUseCase
import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveRealtimeConnectionStateUseCase
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEventNames
import com.dc.melodiasmario.core.model.realtime.RealtimeConnectionState
import com.dc.melodiasmario.core.presentation.job.PresentationJobHandler
import com.dc.melodiasmario.feature.audioeffect.presentation.model.AudioEffectsJobKey
import com.dc.melodiasmario.feature.audioeffect.presentation.state.AudioEffectsUiState
import kotlinx.coroutines.channels.Channel
import kotlinx.coroutines.currentCoroutineContext
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.collectLatest
import kotlinx.coroutines.flow.distinctUntilChanged
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.flow.map
import kotlinx.coroutines.flow.receiveAsFlow
import kotlinx.coroutines.isActive

/** Observes audio effects changes with connection-dependent fallback polling. */
internal class AudioEffectsSnapshotObserver(
    private val presentationJobHandler: PresentationJobHandler<AudioEffectsJobKey>,
    private val uiState: StateFlow<AudioEffectsUiState>,
    private val observeGuildRealtimeUseCase: ObserveGuildRealtimeUseCase,
    private val observeRealtimeConnectionStateUseCase: ObserveRealtimeConnectionStateUseCase,
    private val refreshSnapshot: suspend () -> Unit
) {

    fun start(guildId: String, catchUp: Boolean) {
        val refreshRequests = Channel<Unit>(capacity = Channel.CONFLATED)

        if (catchUp) {
            refreshRequests.trySend(element = Unit)
        }

        presentationJobHandler.launchLatest(key = AudioEffectsJobKey.Refresh) {
            observeRefreshRequests(refreshRequests = refreshRequests)
        }

        presentationJobHandler.launchLatest(key = AudioEffectsJobKey.Realtime) {
            observeRealtime(guildId = guildId, refreshRequests = refreshRequests)
        }

        presentationJobHandler.launchLatest(key = AudioEffectsJobKey.Connection) {
            observeConnection(refreshRequests = refreshRequests)
        }
    }

    /** Stops background reads without cancelling an editor command. */
    fun stop() {
        presentationJobHandler.cancel(key = AudioEffectsJobKey.Realtime)
        presentationJobHandler.cancel(key = AudioEffectsJobKey.Connection)
        presentationJobHandler.cancel(key = AudioEffectsJobKey.Refresh)
    }

    private suspend fun observeRefreshRequests(refreshRequests: Channel<Unit>) {
        refreshRequests.receiveAsFlow()
            .collect {
                uiState.first { state -> !state.isLoading && !state.isCommandInFlight }

                refreshSnapshot()
            }
    }

    private suspend fun observeConnection(refreshRequests: Channel<Unit>) {
        observeRealtimeConnectionStateUseCase()
            .map { connectionState ->
                connectionState == RealtimeConnectionState.Connected
            }
            .distinctUntilChanged()
            .collectLatest { isConnected ->

                isConnected.takeUnless { it }
                    ?.let { pollFallback(refreshRequests = refreshRequests) }
            }
    }

    private suspend fun observeRealtime(guildId: String, refreshRequests: Channel<Unit>) {
        observeGuildRealtimeUseCase(guildId = guildId)
            .collect { event ->
                if (event.eventName.shouldRefreshAudioEffects()) {
                    refreshRequests.trySend(Unit)
                }
            }
    }

    private suspend fun pollFallback(refreshRequests: Channel<Unit>) {
        while (currentCoroutineContext().isActive) {
            delay(timeMillis = REFRESH_INTERVAL_MILLIS)
            refreshRequests.trySend(element = Unit)
        }
    }

    private fun String.shouldRefreshAudioEffects(): Boolean {
        return this in AUDIO_EFFECTS_EVENT_NAMES
    }

    private companion object {
        const val REFRESH_INTERVAL_MILLIS = 5_000L

        val AUDIO_EFFECTS_EVENT_NAMES = setOf(
            MobileRealtimeEventNames.AudioEffectsSnapshotChanged,
            MobileRealtimeEventNames.AudioEffectsChanged,
            MobileRealtimeEventNames.AudioEffectPresetsChanged
        )
    }
}
