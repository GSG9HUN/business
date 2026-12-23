package com.dc.melodiasmario.core.realtime.events

import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEventNames
import com.dc.melodiasmario.core.model.realtime.UserRealtimeEvent
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.filter

/** Selects changes to the authenticated user's favorites. */
internal fun Flow<UserRealtimeEvent>.favoriteChanges(): Flow<UserRealtimeEvent> {
    return filter { event -> event.eventName == MobileRealtimeEventNames.FAVORITES_CHANGED }
}

/** Selects guild membership and access changes for the authenticated user. */
internal fun Flow<UserRealtimeEvent>.guildChanges(): Flow<UserRealtimeEvent> {
    return filter { event ->
        event.eventName == MobileRealtimeEventNames.GUILD_LIST_CHANGED
            || event.eventName == MobileRealtimeEventNames.GUILD_ACCESS_CHANGED
    }
}
