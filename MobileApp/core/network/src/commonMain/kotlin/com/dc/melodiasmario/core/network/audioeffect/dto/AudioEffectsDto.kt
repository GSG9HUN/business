package com.dc.melodiasmario.core.network.audioeffect.dto

import com.dc.melodiasmario.core.model.audioeffect.AudioEffectsSnapshot
import kotlinx.serialization.Serializable

/** Transports the optional confirmed filter snapshot and one page of guild presets. */
@Serializable
data class AudioEffectsDto(
    val filters: AudioFiltersDto? = null,
    val presets: List<String> = emptyList(),
    val canManagePresets: Boolean = false,
    val page: Int = 1,
    val pages: Int = 1
) {

    /** Keeps unavailable settings distinct from a confirmed, neutral filter configuration. */
    fun toDomain(): AudioEffectsSnapshot = AudioEffectsSnapshot(
        settings = filters?.toDomain(),
        presets = presets,
        canManagePresets = canManagePresets,
        page = page,
        pages = pages
    )
}
