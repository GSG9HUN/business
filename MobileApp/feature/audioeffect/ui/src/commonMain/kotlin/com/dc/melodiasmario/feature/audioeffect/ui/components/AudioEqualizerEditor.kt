package com.dc.melodiasmario.feature.audioeffect.ui.components

import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.BoxWithConstraints
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.selection.selectable
import androidx.compose.foundation.selection.selectableGroup
import androidx.compose.material3.LocalContentColor
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.platform.LocalDensity
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.semantics.clearAndSetSemantics
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.tooling.preview.Preview
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MText
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioTheme
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioThemeMode
import com.dc.melodiasmario.core.model.audioeffect.AudioEffectsSettings
import com.dc.melodiasmario.core.model.audioeffect.AudioEffectsSnapshot
import com.dc.melodiasmario.core.model.audioeffect.EqualizerScale
import com.dc.melodiasmario.feature.audioeffect.generated.resources.Res
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_caption
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_decimal
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_frequency
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_gain
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_hz
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_levels
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_equalizer
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_reset_eq
import com.dc.melodiasmario.feature.audioeffect.presentation.AudioEffectsEvent
import com.dc.melodiasmario.feature.audioeffect.presentation.state.AudioEffectsUiState
import com.dc.melodiasmario.feature.audioeffect.ui.formatter.compactFrequency
import com.dc.melodiasmario.feature.audioeffect.ui.formatter.signedGain
import org.jetbrains.compose.resources.stringResource

/** Both the graph and the frequency grid select the same band without modifying the draft. */
@Composable
internal fun AudioEqualizerEditor(uiState: AudioEffectsUiState, onEvent: (AudioEffectsEvent) -> Unit) {
    val gains = uiState.draft.equalizer
    val onSelect: (Int) -> Unit = { index -> onEvent(AudioEffectsEvent.EqualizerBandSelected(index = index)) }
    Column(verticalArrangement = Arrangement.spacedBy(space = 12.dp)) {
        Column(
            modifier = Modifier.fillMaxWidth()
                .background(color = MaterialTheme.colorScheme.surfaceContainer, shape = MaterialTheme.shapes.large)
                .padding(all = 12.dp),
            verticalArrangement = Arrangement.spacedBy(space = 8.dp)
        ) {
            Row(verticalAlignment = Alignment.CenterVertically) {
                Column(modifier = Modifier.weight(weight = 1f)) {
                    MText(
                        text = stringResource(resource = Res.string.audio_effects_equalizer),
                        fontWeight = FontWeight.Bold,
                        fontSize = 17.sp,
                        color = MaterialTheme.colorScheme.onSurface
                    )
                    MText(text = stringResource(resource = Res.string.audio_effects_eq_caption), fontSize = 12.sp)
                }
                TextButton(
                    enabled = uiState.canEdit && gains.any { it != 0f },
                    onClick = { onEvent(AudioEffectsEvent.ResetEqualizer) }
                ) {
                    MText(
                        text = stringResource(resource = Res.string.audio_effects_reset_eq),
                        color = LocalContentColor.current,
                        fontSize = 12.sp
                    )
                }
            }
            AudioEqualizerGraph(
                gains = gains,
                selectedBand = uiState.selectedBand,
                enabled = uiState.canEdit,
                onSelect = onSelect
            )
            Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
                MText(text = stringResource(resource = Res.string.audio_effects_eq_hz), fontSize = 12.sp)
                MText(text = stringResource(resource = Res.string.audio_effects_eq_levels), fontSize = 12.sp)
            }
            FrequencyGrid(gains = gains, selected = uiState.selectedBand, enabled = uiState.canEdit, onSelect = onSelect)
        }
        AudioEqualizerBandEditor(uiState = uiState, onEvent = onEvent)
    }
}

@Composable
private fun FrequencyGrid(gains: List<Float>, selected: Int, enabled: Boolean, onSelect: (Int) -> Unit) {
    val separator = stringResource(resource = Res.string.audio_effects_eq_decimal)
    BoxWithConstraints(modifier = Modifier.fillMaxWidth().selectableGroup()) {
        val columns = if (maxWidth >= 264.dp * LocalDensity.current.fontScale.coerceAtLeast(minimumValue = 1f)) 5 else 3
        Column(verticalArrangement = Arrangement.spacedBy(space = 6.dp)) {
            gains.indices.chunked(size = columns).forEach { row ->
                Row(horizontalArrangement = Arrangement.spacedBy(space = 6.dp)) {
                    row.forEach { index ->
                        FrequencyCell(
                            frequency = EqualizerScale.frequenciesHz[index],
                            value = signedGain(gain = gains[index], separator = separator),
                            separator = separator,
                            selected = index == selected,
                            enabled = enabled,
                            onClick = { onSelect(index) },
                            modifier = Modifier.weight(weight = 1f)
                        )
                    }
                }
            }
        }
    }
}

@Composable
private fun FrequencyCell(
    frequency: Int,
    value: String,
    separator: String,
    selected: Boolean,
    enabled: Boolean,
    onClick: () -> Unit,
    modifier: Modifier
) {
    val colors = MaterialTheme.colorScheme
    val shape = MaterialTheme.shapes.medium
    val background = if (selected) colors.secondaryContainer else colors.surfaceVariant
    val foreground = if (selected) colors.onSecondaryContainer else colors.onSurfaceVariant
    val label = stringResource(resource = Res.string.audio_effects_eq_frequency, formatArgs = arrayOf<Any>(frequency))
    val gain = stringResource(resource = Res.string.audio_effects_eq_gain, formatArgs = arrayOf<Any>(value))
    val compact = compactFrequency(frequency = frequency, separator = separator)

    Column(
        modifier = modifier.heightIn(min = 52.dp)
            .clip(shape = shape)
            .background(color = background)
            .border(width = 1.dp, color = if (selected) colors.secondary else background, shape = shape)
            .selectable(selected = selected, enabled = enabled, role = Role.RadioButton, onClick = onClick)
            .clearAndSetSemantics { contentDescription = "$label, $gain" }
            .padding(vertical = 6.dp),
        horizontalAlignment = Alignment.CenterHorizontally,
        verticalArrangement = Arrangement.Center
    ) {
        MText(text = compact, color = foreground, fontSize = 12.sp)
        MText(text = value, color = foreground, fontWeight = FontWeight.SemiBold, fontSize = 14.sp)
    }
}

@Preview
@Composable
private fun AudioEqualizerEditorPreview() {
    val flat = AudioEffectsSettings()
    val gains = listOf(2f, 3f, 3.5f, 2f, 0f, -1.5f, -1f, 0f, 0f, 1f, 2f, 2f, 1.5f, 1f, 0f)
    val state = AudioEffectsUiState(
        snapshot = AudioEffectsSnapshot(settings = flat, presets = emptyList(), canManagePresets = true, page = 1, pages = 1),
        draft = flat.copy(equalizer = gains),
        synchronized = true,
        isLoading = false
    )
    MelodiasMarioTheme(themeMode = MelodiasMarioThemeMode.Dark) {
        AudioEqualizerEditor(uiState = state, onEvent = {})
    }
}
