package com.dc.melodiasmario.core.realtime.playback

/**
 * Validates incremental changes against the last successfully applied
 * revision of the same guild and logical state stream.
 */
object RealtimeDeltaValidator {

    /**
     * Requests recovery when the local baseline is missing or incomplete.
     */
    fun evaluate(currentVersion: Long?, incomingVersion: Long): DeltaDecision {
        return when {
            incomingVersion <= 0L -> DeltaDecision.Resynchronize

            currentVersion == null -> DeltaDecision.Resynchronize

            incomingVersion <= currentVersion -> DeltaDecision.Ignore

            incomingVersion - currentVersion == 1L -> DeltaDecision.Apply

            else -> DeltaDecision.Resynchronize
        }
    }
}
