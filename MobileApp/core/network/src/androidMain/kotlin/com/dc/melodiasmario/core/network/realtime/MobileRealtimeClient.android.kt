package com.dc.melodiasmario.core.network.realtime

import android.util.Log
import com.dc.melodiasmario.core.common.AppConstants
import com.dc.melodiasmario.core.model.realtime.InvalidDelta
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEventNames
import com.dc.melodiasmario.core.model.realtime.QueueDelta
import com.dc.melodiasmario.core.model.realtime.QueueRevision
import com.dc.melodiasmario.core.model.realtime.RealtimeConnectionState
import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
import com.dc.melodiasmario.core.network.realtime.dto.AudioEffectsRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.BotControlCommandRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.GuildBotStatusRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.PlaybackRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.PlaylistRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.QueueRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.ServerSettingsRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.UserRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.VolumeRealtimeEventDto
import com.microsoft.signalr.HubConnection
import com.microsoft.signalr.HubConnectionBuilder
import java.net.URLEncoder
import java.util.concurrent.TimeUnit
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.channels.awaitClose
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.callbackFlow
import kotlinx.coroutines.launch
import kotlinx.coroutines.runInterruptible
import com.google.gson.JsonElement
import kotlinx.serialization.json.Json

/**
 * Provides a mobile realtime client for the realtime layer.
 */
actual class MobileRealtimeClient {
    private var hubConnection: HubConnection? = null
    private val _connectionState = MutableStateFlow(value = RealtimeConnectionState.Disconnected)

    /**
     * Connection state exposed by mobile realtime client.
     */
    actual val connectionState: StateFlow<RealtimeConnectionState> = _connectionState

    /**
     * Observes realtime events for the requested guild.
     */
    actual fun observeGuild(accessToken: String, guildId: String?, topics: StateFlow<Set<RealtimeTopic>>, recovery: StateFlow<Map<RealtimeTopic, Long>>): Flow<MobileRealtimeEvent> = callbackFlow {
        val initial = topics.value
        var isExpectedClose = false

        connect(
            accessToken = accessToken,
            guildId = guildId,
            topics = initial,
            onEvent = { event ->
                val delivery = trySend(element = event)

                if (delivery.isFailure && !delivery.isClosed) {
                    // Rejoin to recover a complete snapshot after callback buffer overflow.
                    close()
                }
            },
            onClosed = { error ->

                if (!isExpectedClose) {
                    _connectionState.value = RealtimeConnectionState.Reconnecting
                    close(cause = error)
                }
            }
        )

        val connection = hubConnection
        val updates = launch {
            val activeConnection = connection ?: return@launch

            synchronizeSubscriptions(initial = initial, topics = topics, recovery = recovery, guildId = guildId) { target, arguments ->
                val accepted = runInterruptible(context = Dispatchers.IO) {
                    activeConnection
                        .invoke(target, *arguments.toTypedArray())
                        .blockingAwait(TOPIC_TIMEOUT_SECONDS, TimeUnit.SECONDS)
                }

                check(value = accepted) {
                    "SignalR invocation timed out"
                }
            }
        }

        awaitClose {
            updates.cancel()
            isExpectedClose = true
            hubConnection?.stop()
            hubConnection = null
            _connectionState.value = RealtimeConnectionState.Disconnected
        }
    }

    /**
     * Disconnects the realtime transport and releases its active subscription.
     */
    actual suspend fun disconnect() {
        hubConnection?.stop()
        hubConnection = null
        _connectionState.value = RealtimeConnectionState.Disconnected
    }

    private fun connect(accessToken: String, guildId: String?, topics: Set<RealtimeTopic>, onEvent: (realtimeEvent: MobileRealtimeEvent) -> Unit, onClosed: (error: Throwable?) -> Unit) {
        _connectionState.value = RealtimeConnectionState.Connecting

        val connection = HubConnectionBuilder.create(buildHubUrl(accessToken = accessToken, topics = topics))
            .build()

        hubConnection = connection
        registerHandlers(hubConnection = connection, onEvent = onEvent)

        connection.onClosed { error -> onClosed(error) }

        try {
            connection.start().blockingAwait()

            connection.invoke("JoinUserUpdatesAsync").blockingAwait()

            guildId?.let {
                connection.invoke("JoinGuildAsync", guildId).blockingAwait()
            }

            _connectionState.value = RealtimeConnectionState.Connected
        } catch (error: Throwable) {
            connection.stop()
            hubConnection = null
            _connectionState.value = RealtimeConnectionState.Reconnecting
            onClosed(error)
        }
    }

    private fun registerHandlers(hubConnection: HubConnection, onEvent: (realtimeEvent: MobileRealtimeEvent) -> Unit) {
        val decoder = MobileRealtimeEventDecoder()

        val deltaCallbacks = listOf(
            MobileRealtimeEventNames.PLAYBACK_STATE_DELTA,
            MobileRealtimeEventNames.REPEAT_MODE_DELTA,
            MobileRealtimeEventNames.QUEUE_DELTA,
            MobileRealtimeEventNames.QUEUE_REVISION
        )

        deltaCallbacks.forEach { callback ->
            hubConnection.on(
                callback,
                { payload: JsonElement ->
                    val event = decodeRealtimeEvent(
                        decoder = decoder,
                        callback = callback,
                        payload = payload
                    )
                    event?.let(onEvent)
                },
                JsonElement::class.java
            )
        }

        hubConnection.on(
            MobileRealtimeEventNames.PLAYBACK_SNAPSHOT_CHANGED,
            { payload: PlaybackRealtimeEventDto -> onEvent(payload.toDomain()) },
            PlaybackRealtimeEventDto::class.java
        )

        hubConnection.on(
            MobileRealtimeEventNames.VOLUME_CHANGED,
            { payload: VolumeRealtimeEventDto -> onEvent(payload.toDomain()) },
            VolumeRealtimeEventDto::class.java
        )

        hubConnection.on(
            MobileRealtimeEventNames.QUEUE_SNAPSHOT_CHANGED,
            { payload: QueueRealtimeEventDto -> onEvent(payload.toDomain()) },
            QueueRealtimeEventDto::class.java
        )

        hubConnection.on(
            MobileRealtimeEventNames.GUILD_BOT_STATUS_CHANGED,
            { payload: GuildBotStatusRealtimeEventDto -> onEvent(payload.toDomain()) },
            GuildBotStatusRealtimeEventDto::class.java
        )

        BotControlCommandEventNames.forEach { eventName ->
            hubConnection.on(
                eventName,
                { payload: BotControlCommandRealtimeEventDto -> onEvent(payload.toDomain(eventNameOverride = eventName)) },
                BotControlCommandRealtimeEventDto::class.java
            )
        }

        AudioEffectsEventNames.forEach { eventName ->
            hubConnection.on(
                eventName,
                { payload: AudioEffectsRealtimeEventDto -> onEvent(payload.toDomain()) },
                AudioEffectsRealtimeEventDto::class.java
            )
        }

        PlaylistEventNames.forEach { eventName ->
            hubConnection.on(
                eventName,
                { payload: PlaylistRealtimeEventDto -> onEvent(payload.toDomain()) },
                PlaylistRealtimeEventDto::class.java
            )
        }

        UserEventNames.forEach { eventName ->
            hubConnection.on(
                eventName,
                { payload: UserRealtimeEventDto -> onEvent(payload.toDomain()) },
                UserRealtimeEventDto::class.java
            )
        }

        hubConnection.on(
            MobileRealtimeEventNames.SERVER_SETTINGS_CHANGED,
            { payload: ServerSettingsRealtimeEventDto -> onEvent(payload.toDomain()) },
            ServerSettingsRealtimeEventDto::class.java
        )

    }

    private fun decodeRealtimeEvent(decoder: MobileRealtimeEventDecoder, callback: String, payload: JsonElement): MobileRealtimeEvent? {
        val event = try {
            decoder.decode(
                eventName = callback,
                payload = Json.parseToJsonElement(string = payload.toString())
            )
        } catch (error: IllegalArgumentException) {
            Log.w(
                LOG_TAG,
                "Unable to decode realtime callback $callback",
                error
            )

            return when (callback) {
                MobileRealtimeEventNames.QUEUE_DELTA,
                MobileRealtimeEventNames.QUEUE_REVISION ->
                    InvalidDelta(stream = RealtimeTopic.Queue)

                MobileRealtimeEventNames.PLAYBACK_STATE_DELTA,
                MobileRealtimeEventNames.REPEAT_MODE_DELTA ->
                    InvalidDelta(stream = RealtimeTopic.Playback)

                else -> throw error
            }
        }

        when (event) {
            is QueueDelta -> {
                Log.d(
                    LOG_TAG,
                    "QueueDelta received. " +
                        "operation=${event.eventName}, " +
                        "version=${event.version}, " +
                        "streamVersion=${event.streamVersion}, " +
                        "tracks=${event.tracks.order.size}"
                )
            }

            is QueueRevision -> {
                Log.d(
                    LOG_TAG,
                    "QueueRevision received. " +
                        "streamVersion=${event.streamVersion}"
                )
            }

            is InvalidDelta -> {
                Log.w(
                    LOG_TAG,
                    "Invalid delta received. stream=${event.stream}"
                )
            }

            else -> Unit
        }

        return event
    }

    private fun buildHubUrl(accessToken: String, topics: Set<RealtimeTopic>): String {
        val realtimeBaseUrl = AppConstants.URLs.BASE_URL
            .removeSuffix(suffix = "/")
            .removeSuffix(suffix = "/api")

        val encodedToken = URLEncoder.encode(accessToken, "UTF-8")

        return "$realtimeBaseUrl/hubs/mobile" +
            "?access_token=$encodedToken" +
            "&topics=${topics.queryValue()}"
    }

    private companion object {
        const val TOPIC_TIMEOUT_SECONDS = 30L
        const val LOG_TAG = "MobileRealtimeClient"
        val BotControlCommandEventNames = listOf(
            MobileRealtimeEventNames.BOT_CONTROL_COMMAND_CREATED,
            MobileRealtimeEventNames.BOT_CONTROL_COMMAND_STARTED,
            MobileRealtimeEventNames.BOT_CONTROL_COMMAND_SUCCEEDED,
            MobileRealtimeEventNames.BOT_CONTROL_COMMAND_FAILED,
            MobileRealtimeEventNames.BOT_CONTROL_COMMAND_UPDATED,
            MobileRealtimeEventNames.BOT_CONTROL_COMMAND_INTERRUPTED
        )

        val AudioEffectsEventNames = listOf(
            MobileRealtimeEventNames.AUDIO_EFFECTS_SNAPSHOT_CHANGED,
            MobileRealtimeEventNames.AUDIO_EFFECTS_CHANGED,
            MobileRealtimeEventNames.AUDIO_EFFECT_PRESETS_CHANGED
        )

        val PlaylistEventNames = listOf(
            MobileRealtimeEventNames.PLAYLIST_CREATED,
            MobileRealtimeEventNames.PLAYLIST_UPDATED,
            MobileRealtimeEventNames.PLAYLIST_DELETED,
            MobileRealtimeEventNames.PLAYLIST_TRACKS_CHANGED
        )

        val UserEventNames = listOf(
            MobileRealtimeEventNames.FAVORITES_CHANGED,
            MobileRealtimeEventNames.GUILD_LIST_CHANGED,
            MobileRealtimeEventNames.GUILD_ACCESS_CHANGED
        )
    }
}
