package com.dc.melodiasmario.core.network.audioeffect.dto

import kotlinx.serialization.Serializable

/** Karaoke levels and frequency controls. */
@Serializable
data class AudioKaraokeDto(
    val level: Float = 0f,
    val monoLevel: Float = 0f,
    val filterBand: Float = 0f,
    val filterWidth: Float = 0f
)
