package com.dc.melodiasmario.core.network.audioeffect.dto

import kotlinx.serialization.Serializable

/** Low-pass smoothing strength. */
@Serializable
data class AudioLowPassDto(val smoothing: Float = 0f)
