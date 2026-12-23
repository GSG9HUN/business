package com.dc.melodiasmario.core.model.realtime

/** A guild outbox position. Gaps between two events of one type are normal. */
sealed interface VersionedRealtimeEvent : RealtimeEvent {
    /** Zero indicates an unversioned legacy payload unless reset is set. */
    val version: Long

    /** A fenced capture starts a new baseline even after a stream restart. */
    val reset: Boolean
}
