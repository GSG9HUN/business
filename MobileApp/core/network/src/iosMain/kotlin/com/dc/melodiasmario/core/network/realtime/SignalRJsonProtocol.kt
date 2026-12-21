package com.dc.melodiasmario.core.network.realtime

import kotlinx.serialization.json.JsonObject
import kotlinx.serialization.json.add
import kotlinx.serialization.json.buildJsonObject
import kotlinx.serialization.json.put
import kotlinx.serialization.json.putJsonArray

/** Builds outbound SignalR JSON protocol messages. */
internal object SignalRJsonProtocol {

    const val INVOCATION = 1
    const val COMPLETION = 3
    const val PING = 6
    const val CLOSE = 7

    const val USER_INVOCATION_ID = "1"
    const val GUILD_INVOCATION_ID = "2"

    const val RECORD_SEPARATOR = '\u001e'

    private const val PROTOCOL_NAME = "json"
    private const val PROTOCOL_VERSION = 1

    private const val JOIN_USER_UPDATES = "JoinUserUpdatesAsync"
    private const val JOIN_GUILD = "JoinGuildAsync"

    /** Creates the initial SignalR handshake request. */
    fun handshake(): String {
        return buildJsonObject {
            put("protocol", PROTOCOL_NAME)
            put("version", PROTOCOL_VERSION)
        }.toSignalRMessage()
    }

    /** Creates the authenticated user subscription request. */
    fun joinUser(): String {
        return invocation(
            invocationId = USER_INVOCATION_ID,
            target = JOIN_USER_UPDATES,
            arguments = emptyList()
        )
    }

    /** Creates a subscription request for the selected guild. */
    fun joinGuild(guildId: String): String {
        return invocation(
            invocationId = GUILD_INVOCATION_ID,
            target = JOIN_GUILD,
            arguments = listOf(guildId)
        )
    }

    /** Replaces the topic set on the already authenticated connection. */
    fun updateTopics(invocationId: String, topics: String): String {
        return invocation(invocationId = invocationId, target = UPDATE_SUBSCRIPTIONS, arguments = listOf(topics))
    }

    /** Creates a SignalR keep-alive message. */
    fun ping(): String {
        return buildJsonObject {
            put("type", PING)
        }.toSignalRMessage()
    }

    private fun invocation(
        invocationId: String,
        target: String,
        arguments: List<String>
    ): String {
        return buildJsonObject {
            put("type", INVOCATION)
            put("invocationId", invocationId)
            put("target", target)

            putJsonArray("arguments") {
                arguments.forEach { argument -> add(argument) }
            }
        }.toSignalRMessage()
    }

    private fun JsonObject.toSignalRMessage(): String {
        return "$this$RECORD_SEPARATOR"
    }
}
