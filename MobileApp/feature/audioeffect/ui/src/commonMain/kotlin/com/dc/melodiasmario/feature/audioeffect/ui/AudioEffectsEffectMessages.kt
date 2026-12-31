package com.dc.melodiasmario.feature.audioeffect.ui

import androidx.compose.runtime.Composable
import com.dc.melodiasmario.core.commonui.feedback.model.MToastData
import com.dc.melodiasmario.core.commonui.feedback.model.MToastType
import com.dc.melodiasmario.core.presentation.feedback.FeedbackOperation
import com.dc.melodiasmario.feature.audioeffect.generated.resources.Res
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_applied
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_failed
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_preset_deleted
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_preset_saved
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_timeout
import com.dc.melodiasmario.feature.audioeffect.presentation.AudioEffectsEffect
import org.jetbrains.compose.resources.stringResource

/** Maps terminal editor effects to localized toast data. */
internal data class AudioEffectsEffectMessages(
    private val applied: String,
    private val presetSaved: String,
    private val presetDeleted: String,
    private val failed: String,
    private val timedOut: String
) {

    /** Returns feedback for a terminal outcome for a message effect. */
    fun toastDataFor(effect: AudioEffectsEffect.Message): MToastData = when (effect) {
        AudioEffectsEffect.Message.Applied -> success(message = applied, operation = FeedbackOperation.Effects)
        AudioEffectsEffect.Message.PresetSaved -> success(message = presetSaved, operation = FeedbackOperation.Presets)
        AudioEffectsEffect.Message.PresetDeleted -> success(message = presetDeleted, operation = FeedbackOperation.Presets)
        AudioEffectsEffect.Message.Failed -> error(message = failed)
        AudioEffectsEffect.Message.TimedOut -> warning(message = timedOut)
    }

    private fun success(message: String, operation: FeedbackOperation?): MToastData = MToastData(
        message = message,
        type = MToastType.Success,
        operation = operation
    )

    private fun error(message: String): MToastData = MToastData(
        message = message,
        type = MToastType.Error
    )

    private fun warning(message: String): MToastData = MToastData(
        message = message,
        type = MToastType.Warning
    )

}

/** Resolves terminal feedback strings for the current composition. */
@Composable
internal fun audioEffectsEffectMessages(): AudioEffectsEffectMessages = AudioEffectsEffectMessages(
    applied = stringResource(resource = Res.string.audio_effects_applied),
    presetSaved = stringResource(resource = Res.string.audio_effects_preset_saved),
    presetDeleted = stringResource(resource = Res.string.audio_effects_preset_deleted),
    failed = stringResource(resource = Res.string.audio_effects_failed),
    timedOut = stringResource(resource = Res.string.audio_effects_timeout)
)
