package com.dc.melodiasmario.core.model.realtime

/** Represents a notification scoped to an authenticated user. */
data class UserRealtimeEvent(
    val eventName: String,
    val updatedAtUtc: String,
    val reset: Boolean = false,
    val originOperationId: String? = null
): MobileRealtimeEvent
