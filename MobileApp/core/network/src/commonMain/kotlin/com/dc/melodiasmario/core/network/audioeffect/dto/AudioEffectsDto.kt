package com.dc.melodiasmario.core.network.audioeffect.dto

import com.dc.melodiasmario.core.model.audioeffect.AudioEffectsSettings
import com.dc.melodiasmario.core.model.audioeffect.AudioEffectsSnapshot
import kotlin.math.abs
import kotlin.math.floor
import kotlin.math.ln
import kotlinx.serialization.Serializable
import kotlinx.serialization.json.JsonArray
import kotlinx.serialization.json.JsonObject
import kotlinx.serialization.json.JsonPrimitive
import kotlinx.serialization.json.floatOrNull
import kotlinx.serialization.json.intOrNull

/** Transports confirmed filters with whole-decibel EQ and guild-local preset metadata. */
@Serializable
data class AudioEffectsDto(
    val filters: JsonObject? = null,
    val presets: List<String> = emptyList(),
    val canManagePresets: Boolean = false,
    val page: Int = 1,
    val pages: Int = 1
) {

    /** Maps optional built-in filters without leaking JSON or plugin payloads into the domain. */
    fun toDomain(): AudioEffectsSnapshot {
        val settings = filters?.let { filterMap ->
            val timescale = filterMap["timescale"] as? JsonObject
            val equalizer = MutableList(size = 15) { 0 }
            (filterMap["equalizer"] as? JsonArray)?.forEach { bandElement ->
                val band = bandElement as? JsonObject
                val index = (band?.get(key = "band") as? JsonPrimitive)?.intOrNull

                if (index != null && index in equalizer.indices) {
                    val decibelValue = band?.get(key = "gainDb")
                    equalizer[index] = decibelValue?.let { rawDecibelValue ->
                        val decibels = (rawDecibelValue as? JsonPrimitive)?.intOrNull
                        require(value = decibels != null && decibels in -12..12)
                        decibels
                    }
                        ?: lavalinkGainToDecibels(gain = band.number(name = "gain", defaultValue = 0f))
                }
            }

            val effectFields = mapOf(
                "karaoke" to listOf("level", "monoLevel", "filterBand", "filterWidth"),
                "rotation" to listOf("rotationHz"),
                "channelmix" to listOf("leftToLeft", "leftToRight", "rightToLeft", "rightToRight"),
                "lowpass" to listOf("smoothing"),
                "tremolo" to listOf("frequency", "depth"),
                "vibrato" to listOf("frequency", "depth"),
                "distortion" to listOf(
                    "sinOffset",
                    "sinScale",
                    "cosOffset",
                    "cosScale",
                    "tanOffset",
                    "tanScale",
                    "offset",
                    "scale"
                )
            )
            val effects = buildMap {
                effectFields.forEach { (effectName, fields) ->
                    val jsonKey = when (effectName) {
                        "channelmix" -> "channelMix"
                        "lowpass" -> "lowPass"
                        else -> effectName
                    }
                    val effectMap = filterMap[jsonKey] as? JsonObject

                    if (effectMap != null) {
                        put(
                            key = effectName,
                            value = fields.map { fieldName -> effectMap.number(name = fieldName, defaultValue = 0f) })
                    }
                }
                val rate = timescale.number(name = "rate", defaultValue = 1f)

                if (rate != 1f) {
                    put(key = "rate", value = listOf(rate))
                }
            }
            AudioEffectsSettings(
                speed = timescale.number(name = "speed", defaultValue = 1f),
                pitch = timescale.number(name = "pitch", defaultValue = 1f),
                equalizer = equalizer,
                effects = effects
            )
        }
        return AudioEffectsSnapshot(
            settings = settings,
            presets = presets,
            canManagePresets = canManagePresets,
            page = page,
            pages = pages
        )
    }
}

private fun JsonObject?.number(name: String, defaultValue: Float): Float =
    (this?.get(key = name) as? JsonPrimitive)?.floatOrNull ?: defaultValue

/** Maps legacy Lavalink snapshots into the bounded whole-decibel application model. */
private fun lavalinkGainToDecibels(gain: Float): Int {
    require(value = gain.isFinite() && gain in -.25f..1f)
    val decibels = (12.0 * ln(x = 3.0 * gain + 1.0) / ln(x = 4.0))
        .coerceIn(minimumValue = -12.0, maximumValue = 12.0)
    val magnitude = floor(x = abs(x = decibels) + .5).toInt()
    return if (decibels < 0) -magnitude else magnitude
}
