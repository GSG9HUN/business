package com.dc.melodiasmario.core.network.realtime

import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEventNames
import com.dc.melodiasmario.core.network.realtime.dto.AudioEffectsRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.BotControlCommandRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.GuildBotStatusRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.PlaybackRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.PlaybackStateDeltaDto
import com.dc.melodiasmario.core.network.realtime.dto.PlaylistRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.QueueRealtimeEventDto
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

    /** Returns null for unsupported or deliberately ignored event names. */
    fun decode(eventName: String, payload: JsonElement): MobileRealtimeEvent? {
        return when (eventName) {
            MobileRealtimeEventNames.PlaybackSnapshotChanged ->
                json.decodeFromJsonElement<PlaybackRealtimeEventDto>(json = payload).toDomain()

            MobileRealtimeEventNames.VolumeChanged ->
                json.decodeFromJsonElement<VolumeRealtimeEventDto>(json = payload).toDomain()

            MobileRealtimeEventNames.QueueSnapshotChanged ->
                json.decodeFromJsonElement<QueueRealtimeEventDto>(json = payload).toDomain()

            MobileRealtimeEventNames.GuildBotStatusChanged ->
                json.decodeFromJsonElement<GuildBotStatusRealtimeEventDto>(json = payload).toDomain()

            MobileRealtimeEventNames.BotControlCommandCreated,
            MobileRealtimeEventNames.BotControlCommandStarted,
            MobileRealtimeEventNames.BotControlCommandSucceeded,
            MobileRealtimeEventNames.BotControlCommandFailed,
            MobileRealtimeEventNames.BotControlCommandUpdated,
            MobileRealtimeEventNames.BotControlCommandInterrupted ->
                json.decodeFromJsonElement<BotControlCommandRealtimeEventDto>(json = payload).toDomain(eventNameOverride = eventName)

            MobileRealtimeEventNames.AudioEffectsChanged,
            MobileRealtimeEventNames.AudioEffectPresetsChanged,
            MobileRealtimeEventNames.AudioEffectsSnapshotChanged ->
                json.decodeFromJsonElement<AudioEffectsRealtimeEventDto>(json = payload).toDomain()

            MobileRealtimeEventNames.ServerSettingsChanged ->
                json.decodeFromJsonElement<ServerSettingsRealtimeEventDto>(json = payload).toDomain()

            MobileRealtimeEventNames.PlaylistCreated,
            MobileRealtimeEventNames.PlaylistUpdated,
            MobileRealtimeEventNames.PlaylistDeleted,
            MobileRealtimeEventNames.PlaylistTracksChanged ->
                json.decodeFromJsonElement<PlaylistRealtimeEventDto>(json = payload).toDomain()

            MobileRealtimeEventNames.FavoritesChanged,
            MobileRealtimeEventNames.GuildListChanged,
            MobileRealtimeEventNames.GuildAccessChanged ->
                json.decodeFromJsonElement<UserRealtimeEventDto>(json = payload).toDomain()

            MobileRealtimeEventNames.PlaybackStateDelta ->
                json.decodeFromJsonElement<PlaybackStateDeltaDto>(
                    json = payload
                ).toDomain()

            MobileRealtimeEventNames.RepeatModeDelta ->
                json.decodeFromJsonElement<RepeatModeDeltaDto>(
                    json = payload
                ).toDomain()

            else -> null
        }
    }
}
