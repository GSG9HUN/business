package com.dc.melodiasmario.core.network.botcontrol

import com.dc.melodiasmario.core.model.botcontrol.BotControlCommand
import org.koin.core.annotation.Single

/** Validates command ownership metadata and maps remote responses. */
@Single(binds = [BotControlRemoteDataSource::class])
class BotControlRemoteDataSourceImpl(
    private val botControlApiService: BotControlApiService
) : BotControlRemoteDataSource {

    override suspend fun getCommandStatus(
        accessToken: String,
        guildId: String,
        commandId: String
    ): BotControlCommand {
        val commandStatus = botControlApiService.getCommandStatus(
            accessToken = accessToken,
            commandId = commandId
        )

        check(value = commandStatus.commandId == commandId) {
            "Unexpected command identifier"
        }

        check(value = commandStatus.guildId == guildId) {
            "Unexpected command guild"
        }

        return commandStatus.toDomain()
    }
}
