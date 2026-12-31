package com.dc.melodiasmario.core.network.audioeffect.dto

import kotlinx.serialization.Serializable

/** Stereo gains for each input and output channel pair. */
@Serializable
data class AudioChannelMixDto(
    val leftToLeft: Float = 0f,
    val leftToRight: Float = 0f,
    val rightToLeft: Float = 0f,
    val rightToRight: Float = 0f
)
