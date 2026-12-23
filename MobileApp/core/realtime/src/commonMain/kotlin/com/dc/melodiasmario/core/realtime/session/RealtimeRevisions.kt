package com.dc.melodiasmario.core.realtime.session

import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.PlaybackRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.PlaybackStateDelta
import com.dc.melodiasmario.core.model.realtime.QueueDelta
import com.dc.melodiasmario.core.model.realtime.QueueRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RepeatModeDelta
import com.dc.melodiasmario.core.model.realtime.VersionedRealtimeEvent
import kotlin.reflect.KClass

/** Confined to a single connection for one guild and one authentication generation. */
internal class RealtimeRevisions {
    private val latest = mutableMapOf<KClass<out VersionedRealtimeEvent>, Long>()

    /** Accepts a recovery baseline or a strictly newer revision within the same stream. */
    fun accept(event: MobileRealtimeEvent): Boolean {
        if (event !is VersionedRealtimeEvent) {
            return true
        }

        // The reducers own their cursors. A rejected change must not advance either stream.
        if (event is PlaybackStateDelta || event is RepeatModeDelta || event is QueueDelta ||
            event is QueueRealtimeEvent || event is PlaybackRealtimeEvent) {
            return true
        }

        if (event.version == 0L && !event.reset) {
            return true
        }

        val previous = latest[event::class]

        if (previous != null && (event.version < previous || !event.reset && event.version == previous)) {
            return false
        }

        latest[event::class] = event.version
        return true
    }
}
