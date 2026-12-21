package com.dc.melodiasmario.core.data.realtime

/**
 * Represents an active realtime event subscription.
 */
internal class RealtimeSubscription(
    val target: RealtimeTarget,
    val close: () -> Unit
)
