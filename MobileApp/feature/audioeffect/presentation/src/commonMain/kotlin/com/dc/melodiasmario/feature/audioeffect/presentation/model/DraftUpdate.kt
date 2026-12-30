package com.dc.melodiasmario.feature.audioeffect.presentation.model

/** Selects which draft fields may be replaced by a confirmed server read. */
internal enum class DraftUpdate {
    PreserveEdits,
    EqualizerOnly,
    ReplaceAll
}
