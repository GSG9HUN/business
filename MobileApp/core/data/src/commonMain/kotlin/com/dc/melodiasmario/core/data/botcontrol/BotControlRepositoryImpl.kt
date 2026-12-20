package com.dc.melodiasmario.core.data.botcontrol

import com.dc.melodiasmario.core.data.auth.AuthorizedSessionProvider
import com.dc.melodiasmario.core.domain.botcontrol.BotControlRepository
import com.dc.melodiasmario.core.model.botcontrol.BotControlCommand
import com.dc.melodiasmario.core.network.botcontrol.BotControlRemoteDataSource
import org.koin.core.annotation.Single

/** Provides authenticated access to bot command execution states. */
@Single(binds = [BotControlRepository::class])
class BotControlRepositoryImpl(
    private val botControlRemoteDataSource: BotControlRemoteDataSource,
    private val authorizedSessionProvider: AuthorizedSessionProvider
) : BotControlRepository {

    override suspend fun getCommandStatus(
        guildId: String,
        commandId: String
    ): BotControlCommand {
        val accessToken = authorizedSessionProvider.getValidSession()

        return botControlRemoteDataSource.getCommandStatus(
            accessToken = accessToken,
            guildId = guildId,
            commandId = commandId
        )
    }
}
