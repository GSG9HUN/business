package com.dc.melodiasmario.core.network.realtime

import com.dc.melodiasmario.core.model.realtime.InvalidDelta
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEventNames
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
                MobileRealtimeEventNames.QUEUE_DELTA,
                MobileRealtimeEventNames.QUEUE_REVISION ->
                    InvalidDelta(stream = RealtimeTopic.Queue)

                MobileRealtimeEventNames.PLAYBACK_STATE_DELTA,
                MobileRealtimeEventNames.REPEAT_MODE_DELTA ->
                    InvalidDelta(stream = RealtimeTopic.Playback)

                else -> throw error
            }
        }
    }

    private fun decodePayload(eventName: String, payload: JsonElement): MobileRealtimeEvent? {
        return when (eventName) {
            MobileRealtimeEventNames.PLAYBACK_SNAPSHOT_CHANGED ->
                json.decodeFromJsonElement<PlaybackRealtimeEventDto>(json = payload).toDomain()

            MobileRealtimeEventNames.VOLUME_CHANGED ->
                json.decodeFromJsonElement<VolumeRealtimeEventDto>(json = payload).toDomain()

            MobileRealtimeEventNames.QUEUE_DELTA ->
                json.decodeFromJsonElement<QueueDeltaDto>(json = payload).toDomain()

            MobileRealtimeEventNames.QUEUE_REVISION ->
                json.decodeFromJsonElement<QueueRevisionDto>(json = payload).toDomain()

            MobileRealtimeEventNames.QUEUE_SNAPSHOT_CHANGED ->
                json.decodeFromJsonElement<QueueRealtimeEventDto>(json = payload).toDomain()

            MobileRealtimeEventNames.GUILD_BOT_STATUS_CHANGED ->
                json.decodeFromJsonElement<GuildBotStatusRealtimeEventDto>(json = payload).toDomain()

            MobileRealtimeEventNames.BOT_CONTROL_COMMAND_CREATED,
            MobileRealtimeEventNames.BOT_CONTROL_COMMAND_STARTED,
            MobileRealtimeEventNames.BOT_CONTROL_COMMAND_SUCCEEDED,
            MobileRealtimeEventNames.BOT_CONTROL_COMMAND_FAILED,
            MobileRealtimeEventNames.BOT_CONTROL_COMMAND_UPDATED,
            MobileRealtimeEventNames.BOT_CONTROL_COMMAND_INTERRUPTED ->
                json.decodeFromJsonElement<BotControlCommandRealtimeEventDto>(json = payload).toDomain(eventNameOverride = eventName)

            MobileRealtimeEventNames.AUDIO_EFFECTS_CHANGED,
            MobileRealtimeEventNames.AUDIO_EFFECT_PRESETS_CHANGED,
            MobileRealtimeEventNames.AUDIO_EFFECTS_SNAPSHOT_CHANGED ->
                json.decodeFromJsonElement<AudioEffectsRealtimeEventDto>(json = payload).toDomain()

            MobileRealtimeEventNames.SERVER_SETTINGS_CHANGED ->
                json.decodeFromJsonElement<ServerSettingsRealtimeEventDto>(json = payload).toDomain()

            MobileRealtimeEventNames.PLAYLIST_CREATED,
            MobileRealtimeEventNames.PLAYLIST_UPDATED,
            MobileRealtimeEventNames.PLAYLIST_DELETED,
            MobileRealtimeEventNames.PLAYLIST_TRACKS_CHANGED ->
                json.decodeFromJsonElement<PlaylistRealtimeEventDto>(json = payload).toDomain()

            MobileRealtimeEventNames.FAVORITES_CHANGED,
            MobileRealtimeEventNames.GUILD_LIST_CHANGED,
            MobileRealtimeEventNames.GUILD_ACCESS_CHANGED ->
                json.decodeFromJsonElement<UserRealtimeEventDto>(json = payload).toDomain()

            MobileRealtimeEventNames.PLAYBACK_STATE_DELTA ->
                json.decodeFromJsonElement<PlaybackStateDeltaDto>(json = payload).toDomain()

            MobileRealtimeEventNames.REPEAT_MODE_DELTA ->
                json.decodeFromJsonElement<RepeatModeDeltaDto>(json = payload).toDomain()

            else -> null
        }
    }
}
