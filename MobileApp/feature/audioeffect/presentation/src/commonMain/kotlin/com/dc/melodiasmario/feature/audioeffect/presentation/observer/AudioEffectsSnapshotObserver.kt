package com.dc.melodiasmario.feature.audioeffect.presentation.observer

import com.dc.melodiasmario.core.presentation.job.PresentationJobHandler
import com.dc.melodiasmario.feature.audioeffect.presentation.model.AudioEffectsJobKey
import com.dc.melodiasmario.feature.audioeffect.presentation.state.AudioEffectsUiState
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.StateFlow

/** Polls stored snapshots only while editing is available; its job belongs to the ViewModel's shared handler. */
internal class AudioEffectsSnapshotObserver(
    private val presentationJobHandler: PresentationJobHandler<AudioEffectsJobKey>,
    private val uiState: StateFlow<AudioEffectsUiState>,
    private val refreshSnapshot: suspend () -> Unit
) {
    /** Starts the periodic read, replacing any previous editor polling job. */
    fun start() {
        presentationJobHandler.launchLatest(key = AudioEffectsJobKey.Refresh) {
            while (true) {
                delay(timeMillis = REFRESH_INTERVAL_MILLIS)

                if (uiState.value.canEdit) {
                    refreshSnapshot()
                }
            }
        }
    }

    private companion object {
        const val REFRESH_INTERVAL_MILLIS = 5_000L
    }
}
