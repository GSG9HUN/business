package com.dc.melodiasmario.feature.audioeffect.presentation.model

/** Distinguishes lifecycle-owned editor work without cancelling unrelated reads. */
internal enum class AudioEffectsJobKey {
    /** Initial snapshot, manual refresh and preset page reads. */
    Read,
    /** Mutations and playback operations awaiting durable completion. */
    Command,
    /** Periodic stored-snapshot reads. */
    Refresh,
    /** Read-only header status. */
    MusicStatus
}
