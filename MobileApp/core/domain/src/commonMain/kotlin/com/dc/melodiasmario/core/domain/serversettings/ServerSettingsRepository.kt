package com.dc.melodiasmario.core.domain.serversettings

import com.dc.melodiasmario.core.model.botcontrol.BotControlCommand
import com.dc.melodiasmario.core.model.serversettings.ServerSettings
import com.dc.melodiasmario.core.model.serversettings.ServerSettingsChange

/** Authenticated guild preference reads and durable command acceptance. */
interface ServerSettingsRepository {

    /** Reads current settings, management rights and role choices. */
    suspend fun getServerSettings(guildId: String): ServerSettings

    /** Accepts one preference update; terminal completion is tracked separately. */
    suspend fun update(guildId: String, change: ServerSettingsChange): BotControlCommand
}
