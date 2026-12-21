package com.dc.melodiasmario.feature.audioeffect.presentation.observer

import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveGuildRealtimeUseCase
import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveRealtimeConnectionStateUseCase
import com.dc.melodiasmario.core.model.realtime.RealtimeConnectionState
import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
import com.dc.melodiasmario.core.presentation.job.PresentationJobHandler
import com.dc.melodiasmario.core.presentation.realtime.audioEffectsChanges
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
    private val markChange: () -> Long,
    private val refreshIfNeeded: suspend (ticket: Long) -> Unit
) {

    /** Starts background reads and optionally catches up after the editor becomes visible again. */
    fun start(guildId: String, catchUp: Boolean) {
        val refreshRequests = Channel<Long>(capacity = Channel.CONFLATED)

        if (catchUp) {
            refreshRequests.trySend(element = markChange())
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

    private suspend fun observeRefreshRequests(refreshRequests: Channel<Long>) {
        refreshRequests.receiveAsFlow()
            .collect { ticket ->
                uiState.first { state -> !state.isLoading && !state.isCommandInFlight }

                refreshIfNeeded(ticket)
            }
    }

    private suspend fun observeConnection(refreshRequests: Channel<Long>) {
        observeRealtimeConnectionStateUseCase()
            .map { connectionState ->
                connectionState == RealtimeConnectionState.Connected
            }
            .distinctUntilChanged()
            .collectLatest { isConnected ->

                if (!isConnected) {
                    pollFallback(refreshRequests = refreshRequests)
                }
            }
    }

    private suspend fun observeRealtime(guildId: String, refreshRequests: Channel<Long>) {
        observeGuildRealtimeUseCase(guildId = guildId, topics = setOf(RealtimeTopic.AudioEffects))
            .audioEffectsChanges()
            .collect {
                refreshRequests.trySend(element = markChange())
            }
    }

    private suspend fun pollFallback(refreshRequests: Channel<Long>) {
        while (currentCoroutineContext().isActive) {
            delay(timeMillis = REFRESH_INTERVAL_MILLIS)
            refreshRequests.trySend(element = markChange())
        }
    }

    private companion object {
        const val REFRESH_INTERVAL_MILLIS = 5_000L
    }
}
