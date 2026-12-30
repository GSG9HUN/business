package com.dc.melodiasmario.core.network.serversettings.dto

import com.dc.melodiasmario.core.model.serversettings.ServerSettingsChange
import kotlinx.serialization.Serializable

/** Sends one independently acknowledged absolute setting change. */
@Serializable
data class ServerSettingsChangeDto(val setting: String, val enabled: Boolean? = null, val roleId: String? = null)

/** Converts each supported preference to the corresponding gateway field and value. */
internal fun ServerSettingsChange.toDto(): ServerSettingsChangeDto = when (this) {
    is ServerSettingsChange.Persistent -> ServerSettingsChangeDto(setting = "persistent", enabled = enabled)
    is ServerSettingsChange.Autoplay -> ServerSettingsChangeDto(setting = "autoplay", enabled = enabled)
    is ServerSettingsChange.VoteSkip -> ServerSettingsChangeDto(setting = "voteSkip", enabled = enabled)
    is ServerSettingsChange.DjRole -> ServerSettingsChangeDto(setting = "djRole", roleId = roleId)
}
