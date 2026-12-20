package com.dc.melodiasmario.core.domain.botcontrol

import com.dc.melodiasmario.core.model.botcontrol.BotControlCommand

/** Defines access to persisted bot command execution states. */
interface BotControlRepository {

    /** Returns the current execution state of an accepted command. */
    suspend fun getCommandStatus(
        guildId: String,
        commandId: String
    ): BotControlCommand
}
