package com.dc.melodiasmario.core.model.realtime

/**
 * Identifies the queue revision expected by the gateway
 * after publishing an incremental update.
 */
data class QueueRevision(override val guildId: String, val streamVersion: Long) : RealtimeEvent {

    override val eventName: String
        get() = MobileRealtimeEventNames.QUEUE_REVISION
}
