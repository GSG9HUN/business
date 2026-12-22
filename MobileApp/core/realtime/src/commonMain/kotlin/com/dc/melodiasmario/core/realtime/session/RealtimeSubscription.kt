package com.dc.melodiasmario.core.realtime.session

/**
 * Represents an active realtime event subscription.
 */
internal class RealtimeSubscription(
    val target: RealtimeTarget,
    val close: () -> Unit
)
