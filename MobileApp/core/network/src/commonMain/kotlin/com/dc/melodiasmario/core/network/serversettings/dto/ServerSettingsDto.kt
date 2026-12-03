package com.dc.melodiasmario.core.network.serversettings.dto

import com.dc.melodiasmario.core.model.serversettings.ServerSettings
import kotlinx.serialization.Serializable

/** Confirmed settings response including fresh Discord management rights. */
@Serializable
data class ServerSettingsDto(
    val guildName: String,
    val canManage: Boolean,
    val persistent: Boolean,
    val autoplay: Boolean,
    val voteSkip: Boolean,
    val djRoleId: String? = null,
    val roles: List<ServerRoleDto> = emptyList()
) {

    /** Maps only server-confirmed values into the shared model. */
    fun toDomain(): ServerSettings = ServerSettings(
        guildName = guildName,
        canManage = canManage,
        persistent = persistent,
        autoplay = autoplay,
        voteSkip = voteSkip,
        djRoleId = djRoleId,
        roles = roles.map { serverRoleDto -> serverRoleDto.toDomain() }
    )
}
