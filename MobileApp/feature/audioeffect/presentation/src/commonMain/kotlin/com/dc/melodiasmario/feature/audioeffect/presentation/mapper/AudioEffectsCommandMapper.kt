package com.dc.melodiasmario.feature.audioeffect.presentation.mapper

import com.dc.melodiasmario.core.model.audioeffect.AudioEffectCommand
import com.dc.melodiasmario.core.model.audioeffect.AudioEffectsSettings
import com.dc.melodiasmario.core.model.audioeffect.MusicSoundProfile
import com.dc.melodiasmario.feature.audioeffect.presentation.model.AudioEffectControl

/** Compares the draft to confirmed sound in the order used for apply and preset saving. */
internal fun AudioEffectsSettings.changedCommands(confirmedSettings: AudioEffectsSettings?): List<AudioEffectCommand.Setting> {
    val confirmed = confirmedSettings ?: return emptyList()
    return buildList {

        if (speed != confirmed.speed) {
            add(element = AudioEffectCommand.Speed(multiplier = speed))
        }

        if (pitch != confirmed.pitch) {
            add(element = AudioEffectCommand.Pitch(multiplier = pitch))
        }

        addAll(elements = changedEqualizerCommands(confirmedSettings = confirmed))

        AudioEffectControl.entries.forEach { control ->
            val values = effects[control.filterName]

            if (values != confirmed.effects[control.filterName]) {
                add(element = AudioEffectCommand.Filter(name = control.filterName, values = values))
            }
        }
    }
}

/** Selects only changed bands so applying the equalizer leaves unrelated draft edits intact. */
internal fun AudioEffectsSettings.changedEqualizerCommands(
    confirmedSettings: AudioEffectsSettings?
): List<AudioEffectCommand.EqualizerBand> {
    val confirmed = confirmedSettings ?: return emptyList()
    return equalizer.mapIndexedNotNull { index, gain ->
        if (gain == confirmed.equalizer[index]) {
            null
        } else {
            AudioEffectCommand.EqualizerBand(index = index, decibels = gain)
        }
    }
}

/** Only built-in profiles are selectable. Custom presets have a separate name-based action. */
internal fun profileCommand(profile: MusicSoundProfile): AudioEffectCommand.ApplyProfile? = when (profile) {
    MusicSoundProfile.Custom, MusicSoundProfile.Unknown -> null
    MusicSoundProfile.Flat,
    MusicSoundProfile.BassLight,
    MusicSoundProfile.BassHeavy,
    MusicSoundProfile.Nightcore -> AudioEffectCommand.ApplyProfile(profile = profile)
}
