package com.dc.melodiasmario.feature.audioeffect.presentation.mapper

import com.dc.melodiasmario.core.model.audioeffect.AudioEffectsSnapshot
import com.dc.melodiasmario.core.model.audioeffect.mapper.recognizeSoundProfile
import com.dc.melodiasmario.feature.audioeffect.presentation.model.DraftUpdate
import com.dc.melodiasmario.feature.audioeffect.presentation.state.AudioEffectsUiState

/** Reconciles readback with the scope of the submitted command, preserving unrelated edits. */
internal fun AudioEffectsUiState.withSnapshot(snapshot: AudioEffectsSnapshot, draftUpdate: DraftUpdate): AudioEffectsUiState {
    val incoming = snapshot.settings
    val previous = this.snapshot?.settings
    val keepEdits = incoming != null && previous != null && when (draftUpdate) {
        DraftUpdate.PreserveEdits -> dirty
        DraftUpdate.EqualizerOnly -> draft.copy(equalizer = previous.equalizer) != previous
        DraftUpdate.ReplaceAll -> false
    }
    val confirmed = when {
        !keepEdits -> incoming
        draftUpdate == DraftUpdate.EqualizerOnly -> previous.copy(equalizer = incoming.equalizer)
        else -> previous
    }
    val nextDraft = when {
        incoming == null -> draft
        !keepEdits -> incoming
        draftUpdate == DraftUpdate.EqualizerOnly -> draft.copy(equalizer = incoming.equalizer)
        else -> draft
    }

    return copy(
        snapshot = snapshot.copy(settings = confirmed),
        synchronized = incoming != null,
        selectedProfile = confirmed.recognizeSoundProfile(),
        draft = nextDraft,
        loadFailed = incoming == null
    )
}
