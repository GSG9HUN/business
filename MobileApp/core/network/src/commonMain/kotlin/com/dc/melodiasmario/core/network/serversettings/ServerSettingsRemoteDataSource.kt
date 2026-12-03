package com.dc.melodiasmario.core.network.serversettings

import com.dc.melodiasmario.core.model.botcontrol.BotControlCommand
import com.dc.melodiasmario.core.model.serversettings.ServerSettings
import com.dc.melodiasmario.core.model.serversettings.ServerSettingsChange

/** Domain-facing boundary of the typed server settings transport. */
interface ServerSettingsRemoteDataSource {

    /** Reads confirmed guild settings with an access token. */
    suspend fun getServerSettings(accessToken: String, guildId: String): ServerSettings

    /** Sends one durable mutation. */
    suspend fun update(accessToken: String, guildId: String, change: ServerSettingsChange): BotControlCommand
}
