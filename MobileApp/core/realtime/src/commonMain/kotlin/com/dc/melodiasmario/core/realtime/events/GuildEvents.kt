package com.dc.melodiasmario.core.realtime.events

import com.dc.melodiasmario.core.model.realtime.AudioEffectsRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.BotControlCommandRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeEvent
import com.dc.melodiasmario.core.model.realtime.ServerSettingsRealtimeEvent
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.filterIsInstance

/** Selects live sound, preset and synchronization notifications. */
internal fun Flow<RealtimeEvent>.audioEffectsChanges(): Flow<AudioEffectsRealtimeEvent> {
    return filterIsInstance<AudioEffectsRealtimeEvent>()
}

/** Selects guild preference invalidations. */
internal fun Flow<RealtimeEvent>.serverSettingsChanges(): Flow<ServerSettingsRealtimeEvent> {
    return filterIsInstance<ServerSettingsRealtimeEvent>()
}

/** Keeps every command transition so that terminal outcomes cannot be conflated. */
internal fun Flow<RealtimeEvent>.botCommandChanges(): Flow<BotControlCommandRealtimeEvent> {
    return filterIsInstance<BotControlCommandRealtimeEvent>()
}
