package com.dc.melodiasmario.core.realtime.events

import com.dc.melodiasmario.core.model.musicstatus.MusicStatusPart
import com.dc.melodiasmario.core.model.realtime.AudioEffectsRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeEventNames
import com.dc.melodiasmario.core.model.realtime.RealtimeEvent
import com.dc.melodiasmario.core.model.realtime.ServerSettingsRealtimeEvent
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.mapNotNull

/** A fenced join sends both notifications. Settings owns the single full recovery read. */
internal fun Flow<RealtimeEvent>.musicStatusChanges(): Flow<Set<MusicStatusPart>> {
    return mapNotNull { event ->
        when (event) {
            is ServerSettingsRealtimeEvent if event.reset -> MusicStatusPart.entries.toSet()
            is ServerSettingsRealtimeEvent -> setOf(MusicStatusPart.ServerSettings)
            is AudioEffectsRealtimeEvent if event.eventName == RealtimeEventNames.AUDIO_EFFECTS_CHANGED -> setOf(MusicStatusPart.AudioEffects)
            else -> null
        }
    }
}
