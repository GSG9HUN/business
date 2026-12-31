package com.dc.melodiasmario.feature.audioeffect.ui.formatter

import kotlin.math.round

/** Formats a short numeric label without platform-specific formatters. */
internal fun audioDisplayValue(value: Float): String = (round(x = value * 100f) / 100f).toString()

/** Formats a signed half-decibel gain with one fractional digit, independent of platform formatting. */
internal fun signedGain(gain: Float, separator: String): String {
    val steps = (kotlin.math.abs(x = gain) * 2).toInt()
    val prefix = when {
        gain > 0f -> "+"
        gain < 0f -> "−"
        else -> ""
    }
    val fraction = if (steps % 2 == 0) 0 else 5
    return "$prefix${steps / 2}$separator$fraction"
}

/** Uses a compact kHz suffix for the grid. The editor and accessibility label retain the full Hz value. */
internal fun compactFrequency(frequency: Int, separator: String): String {
    if (frequency < 1000) return frequency.toString()

    val thousands = frequency / 1000
    val fraction = frequency % 1000 / 100

    return when (fraction) {
        0 -> "${thousands}k"
        else -> "$thousands$separator${fraction}k"
    }
}
