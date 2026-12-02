package com.dc.melodiasmario.core.network.serversettings.dto

import com.dc.melodiasmario.core.model.serversettings.ServerRole
import kotlinx.serialization.Serializable

/** Typed Discord role transport preserving snowflake precision. */
@Serializable
data class ServerRoleDto(val id: String, val name: String) {

    /** Maps a role to its shared model. */
    fun toDomain(): ServerRole = ServerRole(id = id, name = name)
}
