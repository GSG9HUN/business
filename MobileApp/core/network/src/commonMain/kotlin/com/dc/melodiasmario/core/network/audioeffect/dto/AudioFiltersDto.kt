package com.dc.melodiasmario.core.network.audioeffect.dto

import com.dc.melodiasmario.core.model.audioeffect.AudioEffectsSettings
import com.dc.melodiasmario.core.network.audioeffect.mapper.toEqualizerGains
import kotlinx.serialization.Serializable
import kotlinx.serialization.json.JsonArray

/** Built-in playback filters. The equalizer can contain legacy native gains or half-decibel values. */
@Serializable
data class AudioFiltersDto(
    val timescale: AudioTimescaleDto? = null,
    val equalizer: JsonArray? = null,
    val karaoke: AudioKaraokeDto? = null,
    val rotation: AudioRotationDto? = null,
    val channelMix: AudioChannelMixDto? = null,
    val lowPass: AudioLowPassDto? = null,
    val tremolo: AudioModulationDto? = null,
    val vibrato: AudioModulationDto? = null,
    val distortion: AudioDistortionDto? = null
) {

    /** Converts enabled filters to the parameter order used by the editor and preset commands. */
    fun toDomain(): AudioEffectsSettings = AudioEffectsSettings(
        speed = timescale?.speed ?: 1f,
        pitch = timescale?.pitch ?: 1f,
        equalizer = equalizer.toEqualizerGains(),
        effects = enabledEffects()
    )

    private fun enabledEffects(): Map<String, List<Float>> = buildMap {
        karaoke?.let { filter ->
            put(key = "karaoke", value = listOf(filter.level, filter.monoLevel, filter.filterBand, filter.filterWidth))
        }
        rotation?.let { filter ->
            put(key = "rotation", value = listOf(element = filter.rotationHz))
        }
        channelMix?.let { filter ->
            put(
                key = "channelmix",
                value = listOf(filter.leftToLeft, filter.leftToRight, filter.rightToLeft, filter.rightToRight)
            )
        }
        lowPass?.let { filter ->
            put(key = "lowpass", value = listOf(element = filter.smoothing))
        }
        tremolo?.let { filter ->
            put(key = "tremolo", value = listOf(filter.frequency, filter.depth))
        }
        vibrato?.let { filter ->
            put(key = "vibrato", value = listOf(filter.frequency, filter.depth))
        }
        distortion?.let { filter ->
            put(
                key = "distortion",
                value = listOf(
                    filter.sinOffset,
                    filter.sinScale,
                    filter.cosOffset,
                    filter.cosScale,
                    filter.tanOffset,
                    filter.tanScale,
                    filter.offset,
                    filter.scale
                )
            )
        }

        val rate = timescale?.rate ?: 1f

        if (rate != 1f) {
            put(key = "rate", value = listOf(element = rate))
        }
    }
}
