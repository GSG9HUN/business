package com.dc.melodiasmario.core.network.audioeffect.mapper

import com.dc.melodiasmario.core.model.audioeffect.EqualizerScale
import kotlin.math.ln
import kotlinx.serialization.json.JsonArray
import kotlinx.serialization.json.JsonObject
import kotlinx.serialization.json.JsonPrimitive
import kotlinx.serialization.json.doubleOrNull
import kotlinx.serialization.json.floatOrNull
import kotlinx.serialization.json.intOrNull

/** Expands sparse bands in frequency order. Missing or unsupported band indices leave the neutral gain intact. */
internal fun JsonArray?.toEqualizerGains(): List<Float> {
    val bands = this ?: return EqualizerScale.flat()
    val gains = EqualizerScale.flat().toMutableList()

    for (element in bands) {
        val band = element as? JsonObject ?: continue
        val index = (band["band"] as? JsonPrimitive)?.intOrNull ?: continue

        if (index in gains.indices) {
            gains[index] = band.gainInDecibels()
        }
    }

    return gains
}

private fun JsonObject.gainInDecibels(): Float {
    // An explicitly invalid gainDb must not silently fall back to the legacy gain.
    if ("gainDb" in this) {
        val decibels = (this["gainDb"] as? JsonPrimitive)?.doubleOrNull
        require(value = decibels != null && EqualizerScale.accepts(decibels = decibels))
        return EqualizerScale.snap(decibels = decibels)
    }

    val nativeGain = (this["gain"] as? JsonPrimitive)?.floatOrNull ?: 0f
    require(value = nativeGain.isFinite() && nativeGain in -.25f..1f)
    return EqualizerScale.snap(decibels = 12.0 * ln(x = 3.0 * nativeGain + 1.0) / ln(x = 4.0))
}
