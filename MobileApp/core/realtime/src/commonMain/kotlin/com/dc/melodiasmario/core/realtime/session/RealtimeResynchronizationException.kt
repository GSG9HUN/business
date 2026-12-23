package com.dc.melodiasmario.core.realtime.session

/**
 * Requests a fresh realtime baseline when a delta cannot be applied safely.
 */
internal class RealtimeResynchronizationException(message: String) : Exception(message)
