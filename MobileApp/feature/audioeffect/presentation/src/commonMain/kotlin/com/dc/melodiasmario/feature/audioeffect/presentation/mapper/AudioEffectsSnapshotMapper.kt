package com.dc.melodiasmario.feature.audioeffect.presentation.mapper

import com.dc.melodiasmario.core.model.audioeffect.AudioEffectsSnapshot
import com.dc.melodiasmario.core.model.audioeffect.mapper.recognizeSoundProfile
import com.dc.melodiasmario.feature.audioeffect.presentation.state.AudioEffectsUiState

/** Commits confirmed metadata while preserving unapplied drafts and their original confirmed profile when requested. */
internal fun AudioEffectsUiState.withSnapshot(snapshot: AudioEffectsSnapshot, replaceDraft: Boolean): AudioEffectsUiState {
    val hasConfirmedSettings = snapshot.settings != null
    val preserveConfirmedSettings = hasConfirmedSettings && !replaceDraft && dirty
    val confirmedSnapshot = snapshot.takeUnless { preserveConfirmedSettings }
        ?: snapshot.copy(settings = this.snapshot?.settings)

    return copy(
        snapshot = confirmedSnapshot,
        synchronized = hasConfirmedSettings,
        selectedProfile = confirmedSnapshot.settings.recognizeSoundProfile(),
        draft = snapshot.settings.takeIf { replaceDraft || !dirty } ?: draft,
        loadFailed = !hasConfirmedSettings
    )
}
