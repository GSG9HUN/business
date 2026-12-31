package com.dc.melodiasmario.core.model.audioeffect.curve

import com.dc.melodiasmario.core.model.audioeffect.EqualizerScale

/**
 * Creates the predefined off, low, medium or high bass curve as fifteen fixed EQ bands.
 * @param decibels Supported bass level: 0 (off), 2 (low), 4 (medium) or 5 (high).
 * @return The six predefined low-frequency gains followed by nine neutral bands.
 * @throws IllegalStateException If the requested bass level is unsupported.
 */
fun createBassEqualizerCurve(decibels: Int): List<Float> {
    val bassBands = when (decibels) {
        0 -> listOf(0, 0, 0, 0, 0, 0)
        2 -> listOf(1, 2, 2, 2, 1, 0)
        4 -> listOf(2, 4, 4, 3, 2, 1)
        5 -> listOf(3, 5, 5, 4, 2, 1)
        else -> error(message = "Unsupported bass level: $decibels")
    }
    return List(size = EqualizerScale.frequenciesHz.size) { index ->
        bassBands.getOrElse(index = index) { 0 }.toFloat()
    }
}
