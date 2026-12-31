package com.dc.melodiasmario.core.network.audioeffect.mapper

import com.dc.melodiasmario.core.model.audioeffect.AudioEffectCommand
import com.dc.melodiasmario.core.model.audioeffect.MusicSoundProfile

/** Encodes one operation using the playback API's command syntax and locale-independent numbers. */
internal fun AudioEffectCommand.toApiCommand(): String = when (this) {
    is AudioEffectCommand.Speed -> "speed $multiplier"
    is AudioEffectCommand.Pitch -> "pitch $multiplier"
    is AudioEffectCommand.EqualizerBand -> {
        val gain = decibels.toString().removeSuffix(suffix = ".0")
        "advanced eqdb $index $gain"
    }

    is AudioEffectCommand.Filter -> "advanced $name " + (values?.joinToString(separator = " ") ?: "off")
    is AudioEffectCommand.ApplyProfile -> when (profile) {
        MusicSoundProfile.Flat -> "preset flat"
        MusicSoundProfile.BassLight -> "preset bass-light"
        MusicSoundProfile.BassHeavy -> "preset bass-heavy"
        MusicSoundProfile.Nightcore -> "preset nightcore"
        MusicSoundProfile.Custom, MusicSoundProfile.Unknown -> error(message = "A built-in sound profile is required")
    }

    is AudioEffectCommand.ApplyPreset -> "custom apply $name"
    is AudioEffectCommand.DeletePreset -> "custom delete $name"
    AudioEffectCommand.Reset -> "reset"
}
