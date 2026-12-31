package com.dc.melodiasmario.core.network.guild.dto

import com.dc.melodiasmario.core.model.guild.BotStatus
import kotlinx.serialization.Serializable

/**
 * Represents the guild voice status returned by the gateway.
 */
@Serializable
data class BotStatusDto(
    val isConnectedToVoice: Boolean,
    val connectedVoiceChannelName: String? = null,
    val connectedVoiceUserCount: Int
) {
    /**
     * Maps the network response to the domain model.
     */
    fun toDomain(): BotStatus = BotStatus(
        isConnectedToVoice = isConnectedToVoice,
        connectedVoiceChannelName = connectedVoiceChannelName,
        connectedVoiceUserCount = connectedVoiceUserCount
    )
}
