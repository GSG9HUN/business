package com.dc.melodiasmario.core.realtime.session

import com.dc.melodiasmario.core.model.realtime.AudioEffectsRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.BotControlCommandRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.GuildBotStatusRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.InvalidDelta
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEventNames
import com.dc.melodiasmario.core.model.realtime.PlaybackRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.PlaybackStateDelta
import com.dc.melodiasmario.core.model.realtime.PlaylistRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.QueueDelta
import com.dc.melodiasmario.core.model.realtime.QueueRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.QueueRevision
import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
import com.dc.melodiasmario.core.model.realtime.RepeatModeDelta
import com.dc.melodiasmario.core.model.realtime.ServerSettingsRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.UserRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.VolumeRealtimeEvent

/** Routes an event to collectors of its logical stream. */
internal fun MobileRealtimeEvent.topic(): RealtimeTopic {
    return when (this) {
        is InvalidDelta -> stream

        is PlaybackRealtimeEvent,
        is PlaybackStateDelta,
        is RepeatModeDelta -> RealtimeTopic.Playback

        is VolumeRealtimeEvent -> RealtimeTopic.Volume

        is QueueDelta,
        is QueueRevision,
        is QueueRealtimeEvent -> RealtimeTopic.Queue

        is GuildBotStatusRealtimeEvent -> RealtimeTopic.BotStatus

        is AudioEffectsRealtimeEvent -> RealtimeTopic.AudioEffects

        is ServerSettingsRealtimeEvent -> RealtimeTopic.Settings

        is PlaylistRealtimeEvent -> RealtimeTopic.Playlists

        is BotControlCommandRealtimeEvent -> RealtimeTopic.Commands

        is UserRealtimeEvent -> when (eventName) {
            MobileRealtimeEventNames.FAVORITES_CHANGED ->
                RealtimeTopic.Favorites

            else -> RealtimeTopic.Guilds
        }
    }
}
