package com.dc.melodiasmario.core.model.guild

/**
 * Represents the bot's voice connection within a guild.
 *
 * @property isConnectedToVoice Whether the bot is in a voice channel.
 * @property connectedVoiceChannelName Name of the connected channel.
 * @property connectedVoiceUserCount Number of connected users.
 */
data class BotStatus(
    val isConnectedToVoice: Boolean,
    val connectedVoiceChannelName: String? = null,
    val connectedVoiceUserCount: Int = 0
)
