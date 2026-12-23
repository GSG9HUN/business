package com.dc.melodiasmario.core.realtime.playback

/**
 * Describes whether an incremental state change can be applied safely.
 */
enum class DeltaDecision {
    Apply,
    Ignore,
    Resynchronize
}
