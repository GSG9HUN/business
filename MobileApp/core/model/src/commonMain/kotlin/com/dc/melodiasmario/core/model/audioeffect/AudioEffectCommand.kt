package com.dc.melodiasmario.core.model.audioeffect

/** A single ordered change to guild sound settings or presets. */
sealed interface AudioEffectCommand {

    /** A draft edit that can also be saved without applying it to live playback. */
    sealed interface Setting : AudioEffectCommand

    /** Sets the playback speed multiplier. */
    data class Speed(val multiplier: Float) : Setting

    /** Sets the pitch multiplier. */
    data class Pitch(val multiplier: Float) : Setting

    /** Sets one zero-based band in [EqualizerScale.frequenciesHz] to a half-decibel gain. */
    data class EqualizerBand(val index: Int, val decibels: Float) : Setting

    /** Replaces a filter's ordered parameters, or disables the filter when [values] is null. */
    data class Filter(val name: String, val values: List<Float>?) : Setting

    /** Selects a built-in profile. Custom and unknown identities are display-only. */
    data class ApplyProfile(val profile: MusicSoundProfile) : AudioEffectCommand

    /** Applies a saved preset by its guild-local name. */
    data class ApplyPreset(val name: String) : AudioEffectCommand

    /** Deletes a saved preset without applying the current draft. */
    data class DeletePreset(val name: String) : AudioEffectCommand

    /** Restores neutral settings without affecting output volume. */
    data object Reset : AudioEffectCommand
}
