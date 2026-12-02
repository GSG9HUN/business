package com.dc.melodiasmario.core.model.serversettings

/**
 * Updates one absolute preference; null roleId clears djRole. Server validation remains authoritative.
 * @property setting One of persistent, autoplay, voteSkip or djRole.
 * @property enabled Absolute toggle value; null for a role update.
 * @property roleId Selected role identifier; null explicitly clears djRole.
 */
data class ServerSettingsChange(val setting: String, val enabled: Boolean? = null, val roleId: String? = null)
