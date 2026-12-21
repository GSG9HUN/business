package com.dc.melodiasmario.core.network.realtime

import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEventNames
import com.dc.melodiasmario.core.network.realtime.dto.AudioEffectsRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.BotControlCommandRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.GuildBotStatusRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.PlaybackRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.PlaylistRealtimeEventDto
import com.dc.melodiasmario.core.network.realtime.dto.QueueRealtimeEventDto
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
                json.decodeFromJsonElement<PlaybackRealtimeEventDto>(element = payload).toDomain()

            MobileRealtimeEventNames.VolumeChanged ->
                json.decodeFromJsonElement<VolumeRealtimeEventDto>(element = payload).toDomain()

            MobileRealtimeEventNames.QueueSnapshotChanged ->
                json.decodeFromJsonElement<QueueRealtimeEventDto>(element = payload).toDomain()

            MobileRealtimeEventNames.GuildBotStatusChanged ->
                json.decodeFromJsonElement<GuildBotStatusRealtimeEventDto>(element = payload).toDomain()

            MobileRealtimeEventNames.BotControlCommandCreated,
            MobileRealtimeEventNames.BotControlCommandStarted,
            MobileRealtimeEventNames.BotControlCommandSucceeded,
            MobileRealtimeEventNames.BotControlCommandFailed,
            MobileRealtimeEventNames.BotControlCommandUpdated,
            MobileRealtimeEventNames.BotControlCommandInterrupted ->
                json.decodeFromJsonElement<BotControlCommandRealtimeEventDto>(element = payload).toDomain(eventNameOverride = eventName)

            MobileRealtimeEventNames.AudioEffectsChanged,
            MobileRealtimeEventNames.AudioEffectPresetsChanged,
            MobileRealtimeEventNames.AudioEffectsSnapshotChanged ->
                json.decodeFromJsonElement<AudioEffectsRealtimeEventDto>(element = payload).toDomain()

            MobileRealtimeEventNames.ServerSettingsChanged ->
                json.decodeFromJsonElement<ServerSettingsRealtimeEventDto>(element = payload).toDomain()

            MobileRealtimeEventNames.PlaylistCreated,
            MobileRealtimeEventNames.PlaylistUpdated,
            MobileRealtimeEventNames.PlaylistDeleted,
            MobileRealtimeEventNames.PlaylistTracksChanged ->
                json.decodeFromJsonElement<PlaylistRealtimeEventDto>(element = payload).toDomain()

            MobileRealtimeEventNames.FavoritesChanged,
            MobileRealtimeEventNames.GuildListChanged,
            MobileRealtimeEventNames.GuildAccessChanged ->
                json.decodeFromJsonElement<UserRealtimeEventDto>(element = payload).toDomain()

            else -> null
        }
    }
}
