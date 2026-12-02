package com.dc.melodiasmario.core.network.serversettings.dto

import kotlinx.serialization.Serializable

/** Sends one independently acknowledged absolute setting change. */
@Serializable
data class ServerSettingsChangeDto(val setting: String, val enabled: Boolean? = null, val roleId: String? = null)
