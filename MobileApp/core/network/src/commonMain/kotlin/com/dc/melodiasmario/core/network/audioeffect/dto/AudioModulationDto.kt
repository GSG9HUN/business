package com.dc.melodiasmario.core.network.audioeffect.dto

import kotlinx.serialization.Serializable

/** Frequency and depth shared by tremolo and vibrato. */
@Serializable
data class AudioModulationDto(val frequency: Float = 0f, val depth: Float = 0f)
