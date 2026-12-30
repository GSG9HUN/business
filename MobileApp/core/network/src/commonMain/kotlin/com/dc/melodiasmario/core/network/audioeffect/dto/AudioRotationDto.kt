package com.dc.melodiasmario.core.network.audioeffect.dto

import kotlinx.serialization.Serializable

/** Stereo rotation frequency in hertz. */
@Serializable
data class AudioRotationDto(val rotationHz: Float = 0f)
