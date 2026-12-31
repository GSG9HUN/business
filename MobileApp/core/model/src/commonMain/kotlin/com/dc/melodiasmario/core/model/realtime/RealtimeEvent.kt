package com.dc.melodiasmario.core.model.realtime

/**
 * Defines the interactions handled by realtime presentation logic.
 */
sealed interface RealtimeEvent: MobileRealtimeEvent {
    /**
     * Guild id exposed by realtime event.
     */
    val guildId: String

    /**
     * Event name exposed by realtime event.
     */
    val eventName: String

    /** Client operation that caused this change, absent for independent events and initial state. */
    val originOperationId: String? get() = null
}
