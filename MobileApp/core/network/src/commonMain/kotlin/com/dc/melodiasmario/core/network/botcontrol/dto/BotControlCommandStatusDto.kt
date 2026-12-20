package com.dc.melodiasmario.core.network.botcontrol.dto

import com.dc.melodiasmario.core.model.botcontrol.BotControlCommand
import com.dc.melodiasmario.core.network.botcontrol.mapper.toErrorKey
import kotlinx.serialization.Serializable

/** Represents the persisted execution state of a bot command. */
@Serializable
data class BotControlCommandStatusDto(
    val commandId: String,
    val guildId: String,
    val type: String,
    val state: String,
    val errorMessage: String? = null,
    val resultJson: String? = null
) {

    /** Maps the persisted command state to the shared command model. */
    fun toDomain(): BotControlCommand {
        return BotControlCommand(
            commandId = commandId,
            type = type,
            state = state,
            errorMessage = errorMessage,
            errorKey = resultJson.toErrorKey()
        )
    }
}
