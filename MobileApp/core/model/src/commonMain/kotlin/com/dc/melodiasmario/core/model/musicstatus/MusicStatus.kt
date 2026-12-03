package com.dc.melodiasmario.core.model.musicstatus

import com.dc.melodiasmario.core.model.audioeffect.AudioEffectsSettings
import com.dc.melodiasmario.core.model.serversettings.ServerSettings

/**
 * Complete confirmed music status; failed or unavailable reads are represented by Resource.Error instead.
 * @property serverSettings Successfully loaded guild preferences.
 * @property audioSettings Successfully loaded, available confirmed sound filters.
 */
data class MusicStatus(
    val serverSettings: ServerSettings,
    val audioSettings: AudioEffectsSettings
)
