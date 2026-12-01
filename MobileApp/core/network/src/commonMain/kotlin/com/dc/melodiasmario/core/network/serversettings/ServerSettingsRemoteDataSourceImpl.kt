package com.dc.melodiasmario.core.network.serversettings

import com.dc.melodiasmario.core.model.botcontrol.BotControlCommand
import com.dc.melodiasmario.core.model.serversettings.ServerSettings
import com.dc.melodiasmario.core.model.serversettings.ServerSettingsChange
import com.dc.melodiasmario.core.network.serversettings.dto.ServerSettingsChangeDto
import org.koin.core.annotation.Single

/** Maps typed transport values without manual JSON parsing. */
@Single(binds = [ServerSettingsRemoteDataSource::class])
class ServerSettingsRemoteDataSourceImpl(
    private val serverSettingsApiService: ServerSettingsApiService
) : ServerSettingsRemoteDataSource {
    override suspend fun getServerSettings(accessToken: String, guildId: String): ServerSettings {
        return serverSettingsApiService.getServerSettings(accessToken = accessToken, guildId = guildId).toDomain()
    }

    override suspend fun update(accessToken: String, guildId: String, change: ServerSettingsChange): BotControlCommand {
        return serverSettingsApiService.update(
            accessToken = accessToken,
            guildId = guildId,
            change = ServerSettingsChangeDto(setting = change.setting, enabled = change.enabled, roleId = change.roleId)
        ).toDomain()
    }
}
