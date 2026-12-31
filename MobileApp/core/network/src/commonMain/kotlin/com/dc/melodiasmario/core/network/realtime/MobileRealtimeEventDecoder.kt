package com.dc.melodiasmario.core.network.realtime

import com.dc.melodiasmario.core.model.realtime.InvalidDelta
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeCallbackNames
import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
import com.dc.melodiasmario.core.network.realtime.dto.AudioEffectsRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.BotControlCommandRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.GuildBotStatusRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.PlaybackRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.PlaybackStateDeltaDto
import com.dc.melodiasmario.core.network.realtime.dto.PlaylistRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.QueueDeltaDto
import com.dc.melodiasmario.core.network.realtime.dto.QueueRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.QueueRevisionDto
import com.dc.melodiasmario.core.network.realtime.dto.RepeatModeDeltaDto
import com.dc.melodiasmario.core.network.realtime.dto.ServerSettingsRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.UserRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.VolumeRealtimeEventDto
import kotlinx.serialization.json.Json
import kotlinx.serialization.json.JsonElement
import kotlinx.serialization.json.decodeFromJsonElement

/** Decodes supported SignalR notifications into shared models. */
internal class MobileRealtimeEventDecoder {

    private val json = Json {
        ignoreUnknownKeys = true
        explicitNulls = false
        coerceInputValues = true
    }

    /** Decodes supported events and requests recovery for malformed deltas. */
    fun decode(eventName: String, payload: JsonElement): MobileRealtimeEvent? {
        return try {
            decodePayload(eventName = eventName, payload = payload)
        } catch (error: IllegalArgumentException) {
            when (eventName) {
                RealtimeCallbackNames.QUEUE_DELTA,
                RealtimeCallbackNames.QUEUE_REVISION ->
                    InvalidDelta(stream = RealtimeTopic.Queue)

                RealtimeCallbackNames.PLAYBACK_STATE_DELTA,
                RealtimeCallbackNames.REPEAT_MODE_DELTA ->
                    InvalidDelta(stream = RealtimeTopic.Playback)

                else -> throw error
            }
        }
    }

    private fun decodePayload(eventName: String, payload: JsonElement): MobileRealtimeEvent? {
        return when (eventName) {
            RealtimeCallbackNames.PLAYBACK_SNAPSHOT_CHANGED ->
                json.decodeFromJsonElement<PlaybackRealtimeEventDto>(json = payload).toDomain()

            RealtimeCallbackNames.VOLUME_CHANGED ->
                json.decodeFromJsonElement<VolumeRealtimeEventDto>(json = payload).toDomain()

            RealtimeCallbackNames.QUEUE_DELTA ->
                json.decodeFromJsonElement<QueueDeltaDto>(json = payload).toDomain()

            RealtimeCallbackNames.QUEUE_REVISION ->
                json.decodeFromJsonElement<QueueRevisionDto>(json = payload).toDomain()

            RealtimeCallbackNames.QUEUE_SNAPSHOT_CHANGED ->
                json.decodeFromJsonElement<QueueRealtimeEventDto>(json = payload).toDomain()

            RealtimeCallbackNames.GUILD_BOT_STATUS_CHANGED ->
                json.decodeFromJsonElement<GuildBotStatusRealtimeEventDto>(json = payload).toDomain()

            RealtimeCallbackNames.BOT_CONTROL_COMMAND_CREATED,
            RealtimeCallbackNames.BOT_CONTROL_COMMAND_STARTED,
            RealtimeCallbackNames.BOT_CONTROL_COMMAND_SUCCEEDED,
            RealtimeCallbackNames.BOT_CONTROL_COMMAND_FAILED ->
                json.decodeFromJsonElement<BotControlCommandRealtimeEventDto>(json = payload).toDomain(eventNameOverride = eventName)

            RealtimeCallbackNames.AUDIO_EFFECTS_CHANGED,
            RealtimeCallbackNames.AUDIO_EFFECT_PRESETS_CHANGED,
            RealtimeCallbackNames.AUDIO_EFFECTS_SNAPSHOT_CHANGED ->
                json.decodeFromJsonElement<AudioEffectsRealtimeEventDto>(json = payload).toDomain()

            RealtimeCallbackNames.SERVER_SETTINGS_CHANGED ->
                json.decodeFromJsonElement<ServerSettingsRealtimeEventDto>(json = payload).toDomain()

            RealtimeCallbackNames.PLAYLIST_CREATED,
            RealtimeCallbackNames.PLAYLIST_UPDATED,
            RealtimeCallbackNames.PLAYLIST_DELETED,
            RealtimeCallbackNames.PLAYLIST_TRACKS_CHANGED ->
                json.decodeFromJsonElement<PlaylistRealtimeEventDto>(json = payload).toDomain()

            RealtimeCallbackNames.FAVORITES_CHANGED,
            RealtimeCallbackNames.GUILD_LIST_CHANGED,
            RealtimeCallbackNames.GUILD_MEMBERSHIP_CHANGED,
            RealtimeCallbackNames.GUILD_ACCESS_CHANGED ->
                json.decodeFromJsonElement<UserRealtimeEventDto>(json = payload).toDomain()

            RealtimeCallbackNames.PLAYBACK_STATE_DELTA ->
                json.decodeFromJsonElement<PlaybackStateDeltaDto>(json = payload).toDomain()

            RealtimeCallbackNames.REPEAT_MODE_DELTA ->
                json.decodeFromJsonElement<RepeatModeDeltaDto>(json = payload).toDomain()

            else -> null
        }
    }
}
