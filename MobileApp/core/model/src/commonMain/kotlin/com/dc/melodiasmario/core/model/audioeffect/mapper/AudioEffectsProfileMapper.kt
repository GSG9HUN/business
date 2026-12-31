package com.dc.melodiasmario.core.model.audioeffect.mapper

import com.dc.melodiasmario.core.model.audioeffect.AudioEffectsSettings
import com.dc.melodiasmario.core.model.audioeffect.MusicSoundProfile
import com.dc.melodiasmario.core.model.audioeffect.curve.createBassEqualizerCurve
import kotlin.math.abs

/**
 * Recognizes one shared sound identity without producing display text or backend identifiers.
 * @receiver Confirmed settings, or null when no confirmed sound is available.
 * @return Unknown for absent settings, Custom for unmatched combinations, otherwise the recognized built-in profile.
 */
fun AudioEffectsSettings?.recognizeSoundProfile(): MusicSoundProfile {
    val settings = this ?: return MusicSoundProfile.Unknown

    if (settings.effects.isNotEmpty()) {
        return MusicSoundProfile.Custom
    }

    val neutralEq = settings.equalizer.all { decibels -> decibels == 0f }

    if (neutralEq
        && abs(x = settings.speed - 1.15f) < .0001f
        && abs(x = settings.pitch - 1.15f) < .0001f) {
        return MusicSoundProfile.Nightcore
    }

    if (abs(x = settings.speed - 1f) > .0001f
        || abs(x = settings.pitch - 1f) > .0001f) {
        return MusicSoundProfile.Custom
    }

    if (neutralEq) {
        return MusicSoundProfile.Flat
    }

    return listOf(MusicSoundProfile.BassLight to 2, MusicSoundProfile.BassHeavy to 5).firstOrNull { (_, decibels) ->
        settings.equalizer == createBassEqualizerCurve(decibels = decibels)
    }?.first ?: MusicSoundProfile.Custom
}
