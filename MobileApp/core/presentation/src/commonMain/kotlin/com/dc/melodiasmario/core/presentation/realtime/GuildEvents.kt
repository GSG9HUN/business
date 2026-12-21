package com.dc.melodiasmario.core.presentation.realtime

import com.dc.melodiasmario.core.model.realtime.AudioEffectsRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.BotControlCommandRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.GuildBotStatusRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.PlaybackRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.QueueRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeEvent
import com.dc.melodiasmario.core.model.realtime.ServerSettingsRealtimeEvent
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.filterIsInstance

/** Selects live sound, preset and synchronization notifications. */
fun Flow<RealtimeEvent>.audioEffectsChanges(): Flow<AudioEffectsRealtimeEvent> {
    return filterIsInstance<AudioEffectsRealtimeEvent>()
}

/** Selects guild preference invalidations. */
fun Flow<RealtimeEvent>.serverSettingsChanges(): Flow<ServerSettingsRealtimeEvent> {
    return filterIsInstance<ServerSettingsRealtimeEvent>()
}

/** Preserves the original operation name and the complete playback snapshot. */
fun Flow<RealtimeEvent>.playbackChanges(): Flow<PlaybackRealtimeEvent> {
    return filterIsInstance<PlaybackRealtimeEvent>()
}

/** Preserves the original queue operation and the full queue snapshot. */
fun Flow<RealtimeEvent>.queueChanges(): Flow<QueueRealtimeEvent> {
    return filterIsInstance<QueueRealtimeEvent>()
}

/** Selects changes to the bot's voice connection and listener count. */
fun Flow<RealtimeEvent>.guildBotStatusChanges(): Flow<GuildBotStatusRealtimeEvent> {
    return filterIsInstance<GuildBotStatusRealtimeEvent>()
}

/** Keeps every command transition so that terminal outcomes cannot be conflated. */
fun Flow<RealtimeEvent>.botCommandChanges(): Flow<BotControlCommandRealtimeEvent> {
    return filterIsInstance<BotControlCommandRealtimeEvent>()
}
