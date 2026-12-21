package com.dc.melodiasmario.core.model.realtime

/** Stable wire names shared with the mobile gateway. */
enum class RealtimeTopic {
    Playback,
    Volume,
    Queue,
    BotStatus,
    AudioEffects,
    Settings,
    Playlists,
    Commands,
    Favorites,
    Guilds
}

/** Resolves local delivery even when a legacy server sends every topic. */
fun MobileRealtimeEvent.topic(): RealtimeTopic {
    return when (this) {
        is PlaybackRealtimeEvent -> RealtimeTopic.Playback
        is VolumeRealtimeEvent -> RealtimeTopic.Volume
        is QueueRealtimeEvent -> RealtimeTopic.Queue
        is GuildBotStatusRealtimeEvent -> RealtimeTopic.BotStatus
        is AudioEffectsRealtimeEvent -> RealtimeTopic.AudioEffects
        is ServerSettingsRealtimeEvent -> RealtimeTopic.Settings
        is PlaylistRealtimeEvent -> RealtimeTopic.Playlists
        is BotControlCommandRealtimeEvent -> RealtimeTopic.Commands
        is UserRealtimeEvent -> when (eventName) {
            MobileRealtimeEventNames.FavoritesChanged -> RealtimeTopic.Favorites
            else -> RealtimeTopic.Guilds
        }
    }
}
