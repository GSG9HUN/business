package com.dc.melodiasmario.core.network.realtime

import com.dc.melodiasmario.core.common.AppConstants
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeConnectionState
import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
import io.ktor.client.HttpClient
import io.ktor.client.engine.darwin.Darwin
import io.ktor.client.plugins.websocket.WebSockets
import io.ktor.client.plugins.websocket.webSocketSession
import io.ktor.client.request.header
import io.ktor.http.HttpHeaders
import io.ktor.websocket.Frame
import io.ktor.websocket.WebSocketSession
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.Job
import kotlinx.coroutines.cancel
import kotlinx.coroutines.cancelAndJoin
import kotlinx.coroutines.currentCoroutineContext
import kotlinx.coroutines.delay
import kotlinx.coroutines.ensureActive
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.channelFlow
import kotlinx.coroutines.isActive
import kotlinx.coroutines.job
import kotlinx.coroutines.launch
import kotlinx.coroutines.withTimeoutOrNull
import kotlinx.serialization.json.JsonObject
import kotlinx.serialization.json.contentOrNull
import kotlinx.serialization.json.intOrNull
import kotlinx.serialization.json.jsonArray
import kotlinx.serialization.json.jsonPrimitive

/** Implements the mobile SignalR JSON transport using Ktor Darwin. */
actual class MobileRealtimeClient {

    private val _connectionState = MutableStateFlow(value = RealtimeConnectionState.Disconnected)
    private val activeJob = MutableStateFlow<Job?>(value = null)
    private val eventDecoder = MobileRealtimeEventDecoder()

    actual val connectionState: StateFlow<RealtimeConnectionState> = _connectionState.asStateFlow()

    actual fun observeGuild(
        accessToken: String,
        guildId: String?,
        topics: StateFlow<Set<RealtimeTopic>>
    ): Flow<MobileRealtimeEvent> = channelFlow {
        val initial = topics.value
        val connectionJob = currentCoroutineContext().job

        check(value = activeJob.compareAndSet(expect = null, update = connectionJob)) {
            "A realtime connection is already active"
        }

        _connectionState.value = RealtimeConnectionState.Connecting

        val httpClient = HttpClient(Darwin) {
            followRedirects = false

            install(plugin = WebSockets) {
                maxFrameSize = MAX_FRAME_SIZE
            }
        }

        var activeSession: WebSocketSession? = null

        try {
            val session = withTimeoutOrNull(
                timeMillis = CONNECTION_TIMEOUT_MILLIS
            ) {
                httpClient.webSocketSession(urlString = buildHubUrl() + "?topics=${initial.queryValue()}") {
                    header(
                        key = HttpHeaders.Authorization,
                        value = "Bearer $accessToken"
                    )
                }
            } ?: error("SignalR connection timeout")

            activeSession = session

            val messageReader = SignalRMessageReader(webSocketSession = session)

            val connected = withTimeoutOrNull(timeMillis = HANDSHAKE_TIMEOUT_MILLIS) {
                performHandshake(
                    session = session,
                    messageReader = messageReader
                )

                joinGroups(
                    session = session,
                    messageReader = messageReader,
                    guildId = guildId,
                    onEvent = { event ->
                        send(element = event)
                    }
                )

                true
            } ?: false

            check(value = connected) { "SignalR subscription timeout" }

            _connectionState.value = RealtimeConnectionState.Connected

            val acknowledgements = SignalRTopicUpdates()
            val updates = launch {
                topics.applyChanges(initial = initial) { requested ->
                    acknowledgements.update(session = session, topics = requested)
                }
            }

            val keepAliveJob = launch {
                while (isActive) {
                    delay(timeMillis = KEEP_ALIVE_INTERVAL_MILLIS)

                    session.send(Frame.Text(SignalRJsonProtocol.ping()))
                }
            }

            try {
                while (currentCoroutineContext().isActive) {
                    val message = withTimeoutOrNull(timeMillis = SERVER_TIMEOUT_MILLIS
                    ) {
                        messageReader.read()
                    } ?: error("SignalR server timeout")

                    if (acknowledgements.complete(message = message)) {
                        continue
                    }

                    processMessage(
                        message = message,
                        onEvent = { event ->
                            send(element = event)
                        }
                    )
                }
            } finally {
                updates.cancel()
                keepAliveJob.cancel()
            }
        } catch (cancellationException: CancellationException) {
            currentCoroutineContext().ensureActive()

            throw IllegalStateException("SignalR transport was interrupted", cancellationException)
        } finally {
            activeSession?.cancel()
            httpClient.close()

            if (activeJob.compareAndSet(expect = connectionJob, update = null)) {
                _connectionState.value =
                    if (connectionJob.isActive) {
                        RealtimeConnectionState.Reconnecting
                    } else {
                        RealtimeConnectionState.Disconnected
                    }
            }
        }
    }

    private suspend fun performHandshake(session: WebSocketSession, messageReader: SignalRMessageReader) {
        session.send(Frame.Text(SignalRJsonProtocol.handshake()))

        val response = messageReader.read()

        check(value = response["error"] == null) {
            "SignalR handshake rejected"
        }

        check(value = response["type"] == null) {
            "Invalid SignalR handshake response"
        }
    }

    private suspend fun joinGroups(
        session: WebSocketSession,
        messageReader: SignalRMessageReader,
        guildId: String?,
        onEvent: suspend (event: MobileRealtimeEvent) -> Unit
    ) {
        session.send(Frame.Text(SignalRJsonProtocol.joinUser()))

        awaitCompletion(
            invocationId = SignalRJsonProtocol.USER_INVOCATION_ID,
            messageReader = messageReader,
            onEvent = onEvent
        )

        if (guildId != null) {
            session.send(Frame.Text(SignalRJsonProtocol.joinGuild(guildId = guildId)))

            awaitCompletion(
                invocationId = SignalRJsonProtocol.GUILD_INVOCATION_ID,
                messageReader = messageReader,
                onEvent = onEvent
            )
        }
    }

    private suspend fun awaitCompletion(
        invocationId: String,
        messageReader: SignalRMessageReader,
        onEvent: suspend (event: MobileRealtimeEvent) -> Unit
    ) {
        while (currentCoroutineContext().isActive) {
            val message = messageReader.read()

            val messageType = message["type"]
                ?.jsonPrimitive
                ?.intOrNull

            val receivedInvocationId = message["invocationId"]
                ?.jsonPrimitive
                ?.contentOrNull

            if (messageType == SignalRJsonProtocol.COMPLETION && receivedInvocationId == invocationId) {
                check(value = message["error"] == null) {
                    "SignalR subscription rejected"
                }

                return
            }

            processMessage(message = message, onEvent = onEvent)
        }

        currentCoroutineContext().ensureActive()
    }

    private suspend fun processMessage(
        message: JsonObject,
        onEvent: suspend (event: MobileRealtimeEvent) -> Unit
    ) {
        when (message["type"]?.jsonPrimitive?.intOrNull) {
            SignalRJsonProtocol.INVOCATION -> {
                val eventName = message["target"]
                    ?.jsonPrimitive
                    ?.contentOrNull
                    ?: return

                val payload = message["arguments"]
                    ?.jsonArray
                    ?.firstOrNull()
                    ?: return

                eventDecoder.decode(
                    eventName = eventName,
                    payload = payload
                )?.let { realtimeEvent ->
                    onEvent(realtimeEvent)
                }
            }

            SignalRJsonProtocol.PING -> Unit

            SignalRJsonProtocol.CLOSE -> {
                error("SignalR server closed the connection")
            }

            else -> Unit
        }
    }

    private fun buildHubUrl(): String {
        val baseUrl = AppConstants.URLs.BASE_URL
            .removeSuffix(suffix = "/")
            .removeSuffix(suffix = "/api")

        require(value = baseUrl.startsWith(prefix = "https://")) {
            "A secure realtime endpoint is required"
        }

        return baseUrl.replaceFirst(
            oldValue = "https://",
            newValue = "wss://"
        ) + HUB_PATH
    }

    actual suspend fun disconnect() {
        activeJob.value?.cancelAndJoin()

        _connectionState.value = RealtimeConnectionState.Disconnected
    }

    private companion object {
        const val HUB_PATH = "/hubs/mobile"

        const val CONNECTION_TIMEOUT_MILLIS = 15_000L
        const val HANDSHAKE_TIMEOUT_MILLIS = 20_000L
        const val KEEP_ALIVE_INTERVAL_MILLIS = 10_000L

        const val MAX_FRAME_SIZE = 8L * 1024L * 1024L

        const val SERVER_TIMEOUT_MILLIS = 45_000L
    }
}
