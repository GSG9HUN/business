package com.dc.melodiasmario.core.network.botcontrol

import com.dc.melodiasmario.core.model.botcontrol.BotControlCommand

/** Defines remote access to accepted bot commands. */
interface BotControlRemoteDataSource {

    /** Reads a command belonging to the expected guild. */
    suspend fun getCommandStatus(
        accessToken: String,
        guildId: String,
        commandId: String
    ): BotControlCommand
}
