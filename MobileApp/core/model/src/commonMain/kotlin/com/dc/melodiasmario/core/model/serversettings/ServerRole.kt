package com.dc.melodiasmario.core.model.serversettings

/**
 * A guild-local role available for DJ authorization.
 * @property id Discord snowflake preserved as a string.
 * @property name Current role display name.
 */
data class ServerRole(val id: String, val name: String)
