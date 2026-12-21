package com.dc.melodiasmario.core.network.currenttrack.dto

import kotlinx.serialization.Serializable

/** Confirmed output percentage returned by the volume recovery endpoint. */
@Serializable
data class VolumeDto(val volumePercent: Int? = null)
