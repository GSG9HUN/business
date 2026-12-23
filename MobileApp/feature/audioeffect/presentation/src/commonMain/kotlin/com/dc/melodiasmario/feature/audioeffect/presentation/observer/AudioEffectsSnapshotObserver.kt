package com.dc.melodiasmario.feature.audioeffect.presentation.observer

import com.dc.melodiasmario.core.presentation.job.PresentationJobHandler
import com.dc.melodiasmario.core.realtime.screen.AudioEffectsRealtime
import com.dc.melodiasmario.feature.audioeffect.presentation.model.AudioEffectsJobKey
import com.dc.melodiasmario.feature.audioeffect.presentation.state.AudioEffectsUiState
import kotlinx.coroutines.channels.Channel
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.flow.receiveAsFlow

/** Observes audio effects changes with connection-dependent fallback polling. */
internal class AudioEffectsSnapshotObserver(
    private val presentationJobHandler: PresentationJobHandler<AudioEffectsJobKey>,
    private val uiState: StateFlow<AudioEffectsUiState>,
    private val realtime: AudioEffectsRealtime,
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
        realtime.fallback.observe {
            refreshRequests.trySend(element = markChange())
        }
    }

    private suspend fun observeRealtime(guildId: String, refreshRequests: Channel<Long>) {
        realtime.changes(guildId = guildId).collect {
            refreshRequests.trySend(element = markChange())
        }
    }
}
