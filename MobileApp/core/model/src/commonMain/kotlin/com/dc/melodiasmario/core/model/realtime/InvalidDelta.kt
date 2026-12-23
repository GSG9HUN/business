package com.dc.melodiasmario.core.model.realtime

/** Internal recovery signal for a malformed payload on a known callback. */
data class InvalidDelta(val stream: RealtimeTopic) : MobileRealtimeEvent
