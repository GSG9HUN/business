package com.dc.melodiasmario.core.network.audioeffect.dto

import kotlinx.serialization.Serializable

/** Distortion waveform offsets and scales. */
@Serializable
data class AudioDistortionDto(
    val sinOffset: Float = 0f,
    val sinScale: Float = 0f,
    val cosOffset: Float = 0f,
    val cosScale: Float = 0f,
    val tanOffset: Float = 0f,
    val tanScale: Float = 0f,
    val offset: Float = 0f,
    val scale: Float = 0f
)
