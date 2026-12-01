package com.dc.melodiasmario.feature.audioeffect.presentation.mapper

import com.dc.melodiasmario.core.model.audioeffect.AudioEffectsSettings
import com.dc.melodiasmario.core.model.audioeffect.MusicSoundProfile
import com.dc.melodiasmario.feature.audioeffect.presentation.model.AudioEffectControl

/** Builds only changed filter operations, preserving backend order and native parameter formatting. */
internal fun AudioEffectsSettings.changedCommands(confirmedSettings: AudioEffectsSettings?): List<String> {
    val confirmed = confirmedSettings ?: return emptyList()
    return buildList {

        if (speed != confirmed.speed) {
            add(element = "speed $speed")
        }

        if (pitch != confirmed.pitch) {
            add(element = "pitch $pitch")
        }

        equalizer.forEachIndexed { index, decibels ->

            if (decibels != confirmed.equalizer[index]) {
                add(element = "advanced eqdb $index $decibels")
            }
        }
        AudioEffectControl.entries.forEach { control ->
            val values = effects[control.filterName]

            if (values != confirmed.effects[control.filterName]) {
                add(element = "advanced " + control.filterName + " " + (values?.joinToString(separator = " ") ?: "off"))
            }
        }
    }
}

/** Encodes a built-in profile; Custom and Unknown never produce backend commands. */
internal fun profileCommand(profile: MusicSoundProfile): String? = when (profile) {
    MusicSoundProfile.Flat -> "preset flat"
    MusicSoundProfile.BassLight -> "preset bass-light"
    MusicSoundProfile.BassHeavy -> "preset bass-heavy"
    MusicSoundProfile.Nightcore -> "preset nightcore"
    MusicSoundProfile.Custom, MusicSoundProfile.Unknown -> null
}

/** Encodes a guild-local preset application without changing its user-defined name. */
internal fun customPresetCommand(name: String): String = "custom apply $name"

/** Encodes a guild-local preset deletion. */
internal fun deletePresetCommand(name: String): String = "custom delete $name"

/** Encodes the backend reset operation. */
internal fun resetAudioEffectsCommand(): String = "reset"
