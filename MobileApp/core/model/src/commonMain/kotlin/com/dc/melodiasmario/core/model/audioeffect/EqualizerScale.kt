package com.dc.melodiasmario.core.model.audioeffect

import kotlin.math.abs
import kotlin.math.floor

/** Shared editor scale. Band indices follow the order used by Lavalink and the command contract. */
object EqualizerScale {
    /** Ordered band centers in hertz. */
    val frequenciesHz: List<Int> = listOf(25, 40, 63, 100, 160, 250, 400, 630, 1000, 1600, 2500, 4000, 6300, 10000, 16000)

    /** Lower inclusive gain limit. */
    const val MIN_DB: Float = -12f

    /** Upper inclusive gain limit. */
    const val MAX_DB: Float = 12f

    /** Difference between adjacent values. */
    const val STEP_DB: Float = .5f

    /** Neutral gain for every band. */
    fun flat(): List<Float> = List(size = frequenciesHz.size) { 0f }

    /** Tests a confirmed gain without silently snapping malformed values. */
    fun accepts(decibels: Double): Boolean =
        decibels in MIN_DB.toDouble()..MAX_DB.toDouble() && decibels % STEP_DB.toDouble() == 0.0

    /** Snaps editor input and native gain conversions symmetrically, including negative midpoints. */
    fun snap(decibels: Double): Float {
        require(value = decibels.isFinite())
        val bounded = decibels.coerceIn(minimumValue = MIN_DB.toDouble(), maximumValue = MAX_DB.toDouble())
        val steps = floor(x = abs(x = bounded) / STEP_DB + .5).toInt()
        return (if (bounded < 0) -steps else steps) * STEP_DB
    }
}
