package com.dc.melodiasmario.core.data.realtime

import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEvent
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

        if (event.version == 0L && !event.reset) {
            return true
        }

        val previous = latest[event::class]

        if (!event.reset && previous != null && event.version <= previous) {
            return false
        }

        latest[event::class] = event.version
        return true
    }
}
