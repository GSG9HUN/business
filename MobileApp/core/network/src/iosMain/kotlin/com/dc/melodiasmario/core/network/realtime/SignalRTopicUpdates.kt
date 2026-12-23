package com.dc.melodiasmario.core.network.realtime

import io.ktor.websocket.Frame
import io.ktor.websocket.WebSocketSession
import kotlinx.coroutines.CompletableDeferred
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.withTimeoutOrNull
import kotlinx.serialization.json.JsonObject
import kotlinx.serialization.json.contentOrNull
import kotlinx.serialization.json.intOrNull
import kotlinx.serialization.json.jsonPrimitive

/** One writer awaits acknowledgements from the existing socket reader, without competing for frames. */
internal class SignalRTopicUpdates {
    private val pending = MutableStateFlow<Pair<String, CompletableDeferred<Boolean>>?>(value = null)
    private var sequence = 0L

    /** A rejection or timeout ends this connection. The next handshake uses the newest topic set. */
    suspend fun invoke(session: WebSocketSession, target: String, arguments: List<String>) {
        val id = "topics-${++sequence}"
        val acknowledgement = CompletableDeferred<Boolean>()
        pending.value = id to acknowledgement

        try {
            val accepted = withTimeoutOrNull(timeMillis = TIMEOUT_MILLIS) {
                session.send(Frame.Text(SignalRJsonProtocol.invocation(invocationId = id, target = target, arguments = arguments)))
                acknowledgement.await()
            }

            check(value = accepted == true) { "SignalR invocation failed" }
        } finally {
            pending.value = null
        }
    }

    /** Routes only the completion matching the active invocation. */
    fun complete(message: JsonObject): Boolean {
        val (id, acknowledgement) = pending.value ?: return false

        return !(message["type"]?.jsonPrimitive?.intOrNull != SignalRJsonProtocol.COMPLETION || message["invocationId"]?.jsonPrimitive?.contentOrNull != id)
            && acknowledgement.complete(value = message["error"] == null)
    }

    private companion object {
        const val TIMEOUT_MILLIS = 30_000L
    }
}
