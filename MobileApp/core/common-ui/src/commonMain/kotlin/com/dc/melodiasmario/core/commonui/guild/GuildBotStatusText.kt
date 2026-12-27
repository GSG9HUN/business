package com.dc.melodiasmario.core.commonui.guild

/**
 * Formats the bot's voice connection for guild-related screens.
 */
fun botStatusText(
    isConnectedToVoice: Boolean?,
    connectedVoiceChannelName: String?,
    connectedVoiceUserCount: Int,
    connectedText: String,
    disconnectedText: String,
    unknownText: String,
    connectedInVoiceSuffix: String
): String = when (isConnectedToVoice) {
    null -> unknownText

    false -> disconnectedText

    true -> buildList {
        add(connectedText)

        connectedVoiceChannelName
            ?.takeIf { channelName -> channelName.isNotBlank() }
            ?.let { channelName -> add(channelName) }

        if (connectedVoiceUserCount > 0) {
            add("$connectedVoiceUserCount $connectedInVoiceSuffix")
        }
    }.joinToString(separator = " · ")
}
