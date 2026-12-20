package com.dc.melodiasmario.core.network.realtime

import io.ktor.websocket.Frame
import io.ktor.websocket.WebSocketSession
import kotlinx.coroutines.currentCoroutineContext
import kotlinx.coroutines.ensureActive
import kotlinx.serialization.json.Json
import kotlinx.serialization.json.JsonObject
import kotlinx.serialization.json.jsonObject

/** Reads complete SignalR JSON records from a WebSocket session. */
internal class SignalRMessageReader(private val webSocketSession: WebSocketSession) {

    private var frameData = ByteArray(size = 0)
    private var frameOffset = 0

    private var messageBuffer = ByteArray(size = INITIAL_BUFFER_SIZE)

    private var messageSize = 0

    /** Suspends until a complete SignalR JSON message is available. */
    suspend fun read(): JsonObject {
        while (true) {
            currentCoroutineContext().ensureActive()

            if (frameOffset == frameData.size) {
                readFrame()
            }

            val recordEnd = findRecordEnd()
            val length = recordEnd - frameOffset

            appendBytes(length = length)

            frameOffset = recordEnd

            if (frameOffset < frameData.size) {
                frameOffset++

                return decodeMessage()
            }
        }
    }

    private suspend fun readFrame() {
        when (val frame = webSocketSession.incoming.receive()) {
            is Frame.Text -> {
                frameData = frame.data
                frameOffset = 0
            }

            is Frame.Close -> { error("SignalR WebSocket connection closed") }

            is Frame.Binary -> { error("Unexpected binary SignalR message") }

            else -> {
                frameData = ByteArray(size = 0)
                frameOffset = 0
            }
        }
    }

    private fun findRecordEnd(): Int {
        var index = frameOffset

        while (index < frameData.size && frameData[index] != RECORD_SEPARATOR_BYTE) {
            index++
        }

        return index
    }

    private fun appendBytes(length: Int) {
        if (length > MAX_MESSAGE_SIZE - messageSize) {
            error("SignalR message exceeds the configured size limit")
        }

        val requiredSize = messageSize + length

        if (requiredSize > messageBuffer.size) {
            val newSize = maxOf(requiredSize, messageBuffer.size * 2)
                .coerceAtMost(MAX_MESSAGE_SIZE)

            messageBuffer = messageBuffer.copyOf(newSize = newSize)
        }

        frameData.copyInto(
            destination = messageBuffer,
            destinationOffset = messageSize,
            startIndex = frameOffset,
            endIndex = frameOffset + length
        )

        messageSize = requiredSize
    }

    private fun decodeMessage(): JsonObject {
        val message = messageBuffer.decodeToString(
            startIndex = 0,
            endIndex = messageSize,
            throwOnInvalidSequence = true
        )

        messageSize = 0

        return Json.parseToJsonElement(string = message).jsonObject
    }

    private companion object {
        const val INITIAL_BUFFER_SIZE = 4_096
        const val MAX_MESSAGE_SIZE = 8 * 1024 * 1024

        const val RECORD_SEPARATOR_BYTE = SignalRJsonProtocol.RECORD_SEPARATOR.code.toByte()
    }
}
