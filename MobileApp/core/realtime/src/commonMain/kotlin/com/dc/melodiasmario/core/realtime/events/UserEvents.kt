package com.dc.melodiasmario.core.realtime.events

import com.dc.melodiasmario.core.model.realtime.RealtimeEventNames
import com.dc.melodiasmario.core.model.realtime.UserRealtimeEvent
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.filter

/** Selects changes to the authenticated user's favorites. */
internal fun Flow<UserRealtimeEvent>.favoriteChanges(): Flow<UserRealtimeEvent> {
    return filter { event -> event.eventName == RealtimeEventNames.FAVORITES_CHANGED }
}

/** Selects guild membership and access changes for the authenticated user. */
internal fun Flow<UserRealtimeEvent>.guildChanges(): Flow<UserRealtimeEvent> {
    return filter { event ->
        event.eventName == RealtimeEventNames.GUILD_LIST_CHANGED
            || event.eventName == RealtimeEventNames.GUILD_MEMBERSHIP_CHANGED
            || event.eventName == RealtimeEventNames.GUILD_ACCESS_CHANGED
    }
}
