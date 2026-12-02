package com.dc.melodiasmario.core.data.serversettings

import com.dc.melodiasmario.core.data.auth.AuthorizedSessionProvider
import com.dc.melodiasmario.core.domain.serversettings.ServerSettingsRepository
import com.dc.melodiasmario.core.model.botcontrol.BotControlCommand
import com.dc.melodiasmario.core.model.serversettings.ServerSettings
import com.dc.melodiasmario.core.model.serversettings.ServerSettingsChange
import com.dc.melodiasmario.core.network.serversettings.ServerSettingsRemoteDataSource
import org.koin.core.annotation.Single

/** Supplies refreshed authenticated sessions to server settings transport. */
@Single(binds = [ServerSettingsRepository::class])
class ServerSettingsRepositoryImpl(
    private val serverSettingsRemoteDataSource: ServerSettingsRemoteDataSource,
    private val authorizedSessionProvider: AuthorizedSessionProvider
) : ServerSettingsRepository {
    override suspend fun getServerSettings(guildId: String): ServerSettings {
        return serverSettingsRemoteDataSource.getServerSettings(
            accessToken = authorizedSessionProvider.getValidSession(),
            guildId = guildId
        )
    }

    override suspend fun update(guildId: String, change: ServerSettingsChange): BotControlCommand {
        return serverSettingsRemoteDataSource.update(
            accessToken = authorizedSessionProvider.getValidSession(),
            guildId = guildId,
            change = change
        )
    }
}
