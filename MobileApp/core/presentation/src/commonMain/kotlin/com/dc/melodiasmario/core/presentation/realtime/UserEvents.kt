package com.dc.melodiasmario.core.presentation.realtime

import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEventNames
import com.dc.melodiasmario.core.model.realtime.UserRealtimeEvent
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.filter

/** Selects changes to the authenticated user's favorites. */
fun Flow<UserRealtimeEvent>.favoriteChanges(): Flow<UserRealtimeEvent> {
    return filter { event -> event.eventName == MobileRealtimeEventNames.FavoritesChanged }
}

/** Selects guild membership and access changes for the authenticated user. */
fun Flow<UserRealtimeEvent>.guildChanges(): Flow<UserRealtimeEvent> {
    return filter { event ->
        event.eventName == MobileRealtimeEventNames.GuildListChanged
            || event.eventName == MobileRealtimeEventNames.GuildAccessChanged
    }
}
