package com.dc.melodiasmario.core.network.realtime

import com.dc.melodiasmario.core.common.AppConstants
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEventNames
import com.dc.melodiasmario.core.model.realtime.RealtimeConnectionState
import com.dc.melodiasmario.core.network.realtime.dto.AudioEffectsRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.BotControlCommandRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.GuildBotStatusRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.PlaybackRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.PlaylistRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.QueueRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.ServerSettingsRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.UserRealtimeEventDto
import com.microsoft.signalr.HubConnection
import com.microsoft.signalr.HubConnectionBuilder
import java.net.URLEncoder
import kotlinx.coroutines.channels.awaitClose
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.callbackFlow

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
    actual fun observeGuild(accessToken: String, guildId: String?): Flow<MobileRealtimeEvent> = callbackFlow {
        var isExpectedClose = false

        connect(
            accessToken = accessToken,
            guildId = guildId,
            onEvent = { event -> trySend(element = event) },
            onClosed = { error ->

                if (isExpectedClose) {
                    _connectionState.value = RealtimeConnectionState.Disconnected
                } else {
                    _connectionState.value = RealtimeConnectionState.Reconnecting
                    close(cause = error)
                }
            }
        )

        awaitClose {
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

    private fun connect(
        accessToken: String,
        guildId: String?,
        onEvent: (realtimeEvent: MobileRealtimeEvent) -> Unit,
        onClosed: (error: Throwable?) -> Unit
    ) {
        _connectionState.value = RealtimeConnectionState.Connecting

        val connection = HubConnectionBuilder.create(buildHubUrl(accessToken = accessToken))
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
            hubConnection = null
            _connectionState.value = RealtimeConnectionState.Reconnecting
            onClosed(error)
        }
    }

    private fun registerHandlers(hubConnection: HubConnection, onEvent: (realtimeEvent: MobileRealtimeEvent) -> Unit) {
        PlaybackEventNames.forEach { eventName ->
            hubConnection.on(
                eventName,
                { payload: PlaybackRealtimeEventDto -> onEvent(payload.toDomain()) },
                PlaybackRealtimeEventDto::class.java
            )
        }

        QueueEventNames.forEach { eventName ->
            hubConnection.on(
                eventName,
                { payload: QueueRealtimeEventDto -> onEvent(payload.toDomain()) },
                QueueRealtimeEventDto::class.java
            )
        }

        GuildBotStatusEventNames.forEach { eventName ->
            hubConnection.on(
                eventName,
                { payload: GuildBotStatusRealtimeEventDto -> onEvent(payload.toDomain()) },
                GuildBotStatusRealtimeEventDto::class.java
            )
        }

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
            MobileRealtimeEventNames.ServerSettingsChanged,
            { payload: ServerSettingsRealtimeEventDto -> onEvent(payload.toDomain()) },
            ServerSettingsRealtimeEventDto::class.java
        )
    }

    private fun buildHubUrl(accessToken: String): String {
        val realtimeBaseUrl = AppConstants.URLs.BASE_URL.removeSuffix(suffix = "/api")
        val encodedToken = URLEncoder.encode(accessToken, "UTF-8")

        return "$realtimeBaseUrl/hubs/mobile?access_token=$encodedToken"
    }

    private companion object {
        val PlaybackEventNames = listOf(
            MobileRealtimeEventNames.PlaybackSnapshotChanged,
            MobileRealtimeEventNames.CurrentTrackChanged,
            MobileRealtimeEventNames.PlaybackStarted,
            MobileRealtimeEventNames.PlaybackPositionChanged,
            MobileRealtimeEventNames.PlaybackPaused,
            MobileRealtimeEventNames.PlaybackResumed,
            MobileRealtimeEventNames.PlaybackStopped,
            MobileRealtimeEventNames.PlaybackSkipped,
            MobileRealtimeEventNames.PlaybackPreviousStarted,
            MobileRealtimeEventNames.RepeatModeChanged,
            MobileRealtimeEventNames.PlaybackLoadFailed
        )

        val QueueEventNames = listOf(
            MobileRealtimeEventNames.QueueSnapshotChanged,
            MobileRealtimeEventNames.QueueItemAdded,
            MobileRealtimeEventNames.QueueItemsAdded,
            MobileRealtimeEventNames.QueueItemRemoved,
            MobileRealtimeEventNames.QueueCleared,
            MobileRealtimeEventNames.QueueShuffled,
            MobileRealtimeEventNames.QueueItemMoved,
            MobileRealtimeEventNames.QueueItemClaimed,
            MobileRealtimeEventNames.QueueCompacted,
            MobileRealtimeEventNames.RepeatListSnapshotChanged
        )

        val GuildBotStatusEventNames = listOf(
            MobileRealtimeEventNames.GuildBotStatusChanged,
            MobileRealtimeEventNames.BotJoinedVoiceChannel,
            MobileRealtimeEventNames.BotLeftVoiceChannel,
            MobileRealtimeEventNames.BotVoiceUserCountChanged
        )

        val BotControlCommandEventNames = listOf(
            MobileRealtimeEventNames.BotControlCommandCreated,
            MobileRealtimeEventNames.BotControlCommandStarted,
            MobileRealtimeEventNames.BotControlCommandSucceeded,
            MobileRealtimeEventNames.BotControlCommandFailed,
            MobileRealtimeEventNames.BotControlCommandInterrupted,
            MobileRealtimeEventNames.BotControlCommandUpdated
        )

        val AudioEffectsEventNames = listOf(
            MobileRealtimeEventNames.AudioEffectsSnapshotChanged,
            MobileRealtimeEventNames.AudioEffectsChanged,
            MobileRealtimeEventNames.AudioEffectPresetsChanged
        )

        val PlaylistEventNames = listOf(
            MobileRealtimeEventNames.PlaylistCreated,
            MobileRealtimeEventNames.PlaylistUpdated,
            MobileRealtimeEventNames.PlaylistDeleted,
            MobileRealtimeEventNames.PlaylistTracksChanged
        )

        val UserEventNames = listOf(
            MobileRealtimeEventNames.FavoritesChanged,
            MobileRealtimeEventNames.GuildListChanged,
            MobileRealtimeEventNames.GuildAccessChanged
        )
    }
}
