package com.dc.melodiasmario.core.model.audioeffect

/** Confirmed or locally edited sound settings; output volume is deliberately independent.
 * @property speed Playback speed multiplier.
 * @property pitch Pitch multiplier.
 * @property equalizer Fifteen whole-decibel gains in source-frequency order, each in -12..12.
 * @property effects Complete numeric parameter lists for enabled built-in advanced filters.
 */
data class AudioEffectsSettings(
    val speed: Float = 1f,
    val pitch: Float = 1f,
    val equalizer: List<Int> = List(size = 15) { 0 },
    val effects: Map<String, List<Float>> = emptyMap()
)
