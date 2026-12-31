package com.dc.melodiasmario.feature.audioeffect.ui.components

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.material3.Button
import androidx.compose.material3.FilledTonalButton
import androidx.compose.material3.LocalContentColor
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.Surface
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.semantics.clearAndSetSemantics
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.tooling.preview.Preview
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MText
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioTheme
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioThemeMode
import com.dc.melodiasmario.core.model.audioeffect.EqualizerScale
import com.dc.melodiasmario.feature.audioeffect.generated.resources.Res
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_air
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_apply
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_apply_idle
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_band
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_bass
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_decimal
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_decrease
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_detail
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_discard
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_frequency
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_gain
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_increase
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_lower
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_presence
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_sub
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_voice
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_warmth
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_zero
import com.dc.melodiasmario.feature.audioeffect.presentation.AudioEffectsEvent
import com.dc.melodiasmario.feature.audioeffect.presentation.state.AudioEffectsUiState
import com.dc.melodiasmario.feature.audioeffect.ui.formatter.signedGain
import org.jetbrains.compose.resources.stringResource

/** Edits a single draft band. The two actions below the scale apply only to EQ changes. */
@Composable
internal fun AudioEqualizerBandEditor(uiState: AudioEffectsUiState, onEvent: (AudioEffectsEvent) -> Unit) {
    val index = uiState.selectedBand
    val frequency = EqualizerScale.frequenciesHz[index]
    val gain = uiState.draft.equalizer[index]
    val label = stringResource(resource = Res.string.audio_effects_eq_band, formatArgs = arrayOf<Any>(frequency.toString()))

    Surface(shape = MaterialTheme.shapes.large, color = MaterialTheme.colorScheme.surfaceContainer) {
        Column(modifier = Modifier.fillMaxWidth().padding(all = 16.dp)) {
            Row(verticalAlignment = Alignment.CenterVertically) {
                Column(modifier = Modifier.weight(weight = 1f)) {
                    MText(
                        text = stringResource(
                            resource = Res.string.audio_effects_eq_frequency,
                            formatArgs = arrayOf<Any>(frequency)
                        ),
                        fontWeight = FontWeight.Bold,
                        fontSize = 21.sp,
                        lineHeight = 26.sp,
                        color = MaterialTheme.colorScheme.onSurface
                    )
                    MText(text = bandHint(frequency = frequency), fontSize = 12.sp)
                }
                TextButton(
                    enabled = uiState.canEdit && gain != 0f,
                    onClick = { onEvent(AudioEffectsEvent.EqualizerChanged(index = index, decibels = 0f)) }
                ) {
                    MText(text = stringResource(resource = Res.string.audio_effects_eq_zero), color = LocalContentColor.current)
                }
            }
            GainStepper(gain = gain, enabled = uiState.canEdit) { increase ->
                onEvent(AudioEffectsEvent.EqualizerStepped(index = index, increase = increase))
            }
            AudioSoundSlider(
                label = label,
                value = gain,
                range = EqualizerScale.MIN_DB..EqualizerScale.MAX_DB,
                enabled = uiState.canEdit,
                onValueChange = { value -> onEvent(AudioEffectsEvent.EqualizerChanged(index = index, decibels = value)) },
                modifier = Modifier.fillMaxWidth(),
                activeColor = MaterialTheme.colorScheme.secondary,
                centeredTrack = true,
                steps = ((EqualizerScale.MAX_DB - EqualizerScale.MIN_DB) / EqualizerScale.STEP_DB).toInt() - 1
            )
            Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
                listOf("−12", "−6", "0", "+6", "+12").forEach { tick ->
                    MText(text = tick, fontSize = 12.sp)
                }
            }
            EqualizerActions(changes = uiState.changedBandCount, enabled = uiState.canEdit, onEvent = onEvent)
        }
    }
}

@Composable
private fun bandHint(frequency: Int): String {
    val hint = when {
        frequency <= 40 -> Res.string.audio_effects_eq_sub
        frequency <= 100 -> Res.string.audio_effects_eq_bass
        frequency <= 250 -> Res.string.audio_effects_eq_warmth
        frequency <= 630 -> Res.string.audio_effects_eq_lower
        frequency <= 1600 -> Res.string.audio_effects_eq_voice
        frequency <= 4000 -> Res.string.audio_effects_eq_presence
        frequency <= 10000 -> Res.string.audio_effects_eq_detail
        else -> Res.string.audio_effects_eq_air
    }
    return stringResource(resource = hint)
}

@Composable
private fun GainStepper(gain: Float, enabled: Boolean, onStep: (Boolean) -> Unit) {
    val separator = stringResource(resource = Res.string.audio_effects_eq_decimal)
    val value = signedGain(gain = gain, separator = separator)

    Row(modifier = Modifier.fillMaxWidth().padding(top = 12.dp), verticalAlignment = Alignment.CenterVertically) {
        StepButton(increase = false, enabled = enabled && gain > EqualizerScale.MIN_DB, onStep = onStep)
        MText(
            modifier = Modifier.weight(weight = 1f),
            text = stringResource(resource = Res.string.audio_effects_eq_gain, formatArgs = arrayOf<Any>(value)),
            fontSize = 28.sp,
            lineHeight = 34.sp,
            fontWeight = FontWeight.Bold,
            color = MaterialTheme.colorScheme.secondary
        )
        StepButton(increase = true, enabled = enabled && gain < EqualizerScale.MAX_DB, onStep = onStep)
    }
}

@Composable
private fun StepButton(increase: Boolean, enabled: Boolean, onStep: (Boolean) -> Unit) {
    val action = if (increase) Res.string.audio_effects_eq_increase else Res.string.audio_effects_eq_decrease
    val label = stringResource(resource = action)

    FilledTonalButton(
        modifier = Modifier.size(size = 48.dp),
        enabled = enabled,
        contentPadding = PaddingValues(all = 0.dp),
        onClick = { onStep(increase) }
    ) {
        MText(
            modifier = Modifier.clearAndSetSemantics { contentDescription = label },
            text = if (increase) "+" else "−",
            fontSize = 24.sp,
            lineHeight = 28.sp,
            color = LocalContentColor.current
        )
    }
}

@Composable
private fun EqualizerActions(changes: Int, enabled: Boolean, onEvent: (AudioEffectsEvent) -> Unit) {
    val canSubmit = enabled && changes > 0
    val applyLabel = if (changes > 0) {
        stringResource(resource = Res.string.audio_effects_eq_apply, formatArgs = arrayOf<Any>(changes))
    } else {
        stringResource(resource = Res.string.audio_effects_eq_apply_idle)
    }
    Row(
        modifier = Modifier.fillMaxWidth().padding(top = 16.dp),
        horizontalArrangement = Arrangement.spacedBy(space = 8.dp)
    ) {
        OutlinedButton(
            enabled = canSubmit,
            onClick = { onEvent(AudioEffectsEvent.DiscardEqualizer) },
            contentPadding = PaddingValues(horizontal = 12.dp, vertical = 10.dp)
        ) {
            MText(text = stringResource(resource = Res.string.audio_effects_eq_discard), color = LocalContentColor.current)
        }
        Button(
            enabled = canSubmit,
            modifier = Modifier.weight(weight = 1f),
            contentPadding = PaddingValues(horizontal = 8.dp, vertical = 10.dp),
            onClick = { onEvent(AudioEffectsEvent.ApplyEqualizer) }
        ) {
            MText(text = applyLabel, color = LocalContentColor.current, fontWeight = FontWeight.SemiBold)
        }
    }
}

@Preview
@Composable
private fun AudioEqualizerBandEditorPreview() {
    MelodiasMarioTheme(themeMode = MelodiasMarioThemeMode.Dark) {
        AudioEqualizerBandEditor(uiState = AudioEffectsUiState(isLoading = false, synchronized = true), onEvent = {})
    }
}
