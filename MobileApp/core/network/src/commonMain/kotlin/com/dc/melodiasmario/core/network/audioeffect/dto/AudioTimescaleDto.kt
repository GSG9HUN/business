package com.dc.melodiasmario.core.network.audioeffect.dto

import kotlinx.serialization.Serializable

/** Playback multipliers, each neutral at one. */
@Serializable
data class AudioTimescaleDto(val speed: Float = 1f, val pitch: Float = 1f, val rate: Float = 1f)
