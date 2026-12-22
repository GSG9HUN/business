package com.dc.melodiasmario.core.realtime.session

import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.PlaybackRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.VersionedRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.VolumeRealtimeEvent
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

        // Full playback also establishes a volume baseline. A volume update never advances playback.
        if (event is PlaybackRealtimeEvent) {
            val volumeVersion = latest[VolumeRealtimeEvent::class]

            if (event.reset || volumeVersion == null || event.version > volumeVersion) {
                latest[VolumeRealtimeEvent::class] = event.version
            }
        }

        latest[event::class] = event.version
        return true
    }
}
