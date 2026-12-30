package com.dc.melodiasmario.feature.audioeffect.ui.components

import androidx.compose.foundation.Canvas
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Slider
import androidx.compose.material3.SliderDefaults
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.StrokeCap
import androidx.compose.ui.platform.LocalLayoutDirection
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.tooling.preview.Preview
import androidx.compose.ui.unit.LayoutDirection
import androidx.compose.ui.unit.dp
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MText
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioTheme
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioThemeMode
import com.dc.melodiasmario.feature.audioeffect.ui.formatter.audioDisplayValue

/**
 * Renders a compact circular thumb while preserving the slider's accessible touch target.
 * @param steps Number of intermediate selectable values; zero keeps continuous controls.
 * @param centeredTrack Highlights the EQ gain between zero and the current value.
 */
@Composable
internal fun AudioSoundSlider(
    label: String,
    value: Float,
    range: ClosedFloatingPointRange<Float>,
    enabled: Boolean,
    onValueChange: (value: Float) -> Unit,
    modifier: Modifier = Modifier,
    activeColor: Color = MaterialTheme.colorScheme.primary,
    centeredTrack: Boolean = false,
    steps: Int = 0
) {
    val trackColor = MaterialTheme.colorScheme.outlineVariant
    val rtl = LocalLayoutDirection.current == LayoutDirection.Rtl
    Slider(
        value = value.coerceIn(range = range),
        onValueChange = onValueChange,
        enabled = enabled,
        valueRange = range,
        steps = steps,
        colors = SliderDefaults.colors(
            activeTrackColor = if (centeredTrack) activeColor else MaterialTheme.colorScheme.outlineVariant,
            inactiveTrackColor = MaterialTheme.colorScheme.outlineVariant,
            disabledActiveTrackColor = MaterialTheme.colorScheme.outlineVariant,
            disabledInactiveTrackColor = MaterialTheme.colorScheme.outlineVariant,
            thumbColor = activeColor
        ),
        modifier = modifier.semantics { contentDescription = label },
        track = {
            Canvas(modifier = Modifier.fillMaxWidth().height(height = 4.dp)) {
                val left = Offset(x = 0f, y = center.y)
                val right = Offset(x = size.width, y = center.y)
                drawLine(color = trackColor, start = left, end = right, strokeWidth = size.height, cap = StrokeCap.Round)
                if (centeredTrack) {
                    val fraction = (value - range.start) / (range.endInclusive - range.start)
                    val x = size.width * if (rtl) 1f - fraction else fraction
                    val color = if (enabled) activeColor else trackColor
                    drawLine(color = color, start = center, end = Offset(x = x, y = center.y), strokeWidth = size.height)
                    drawLine(
                        color = color,
                        start = Offset(x = center.x, y = -3.dp.toPx()),
                        end = Offset(x = center.x, y = size.height + 3.dp.toPx()),
                        strokeWidth = 2.dp.toPx()
                    )
                }
            }
        },
        thumb = {
            Box(modifier = Modifier.height(height = 48.dp), contentAlignment = Alignment.Center) {
                Box(
                    modifier = Modifier.size(size = if (centeredTrack) 22.dp else 13.dp)
                        .background(
                            color = if (enabled) activeColor else MaterialTheme.colorScheme.onSurface.copy(alpha = .38f),
                            shape = CircleShape
                        )
                )
            }
        }
    )
}

/** Shows the label at left and its highlighted current value at right, above the slider. */
@Composable
internal fun AudioLabeledSlider(
    label: String,
    value: Float,
    range: ClosedFloatingPointRange<Float>,
    enabled: Boolean,
    onValueChange: (value: Float) -> Unit,
    unit: String = ""
) {
    Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
        MText(text = label, color = MaterialTheme.colorScheme.onSurface)
        MText(text = audioDisplayValue(value = value) + unit, color = MaterialTheme.colorScheme.secondary,
            style = MaterialTheme.typography.labelLarge)
    }
    AudioSoundSlider(label = label, value = value, range = range, enabled = enabled, onValueChange = onValueChange)
}

@Preview(showBackground = true)
@Composable
private fun AudioSoundSliderPreview() {
    MelodiasMarioTheme(themeMode = MelodiasMarioThemeMode.Dark) {
        var speed by remember { mutableStateOf(value = 1f) }
        AudioLabeledSlider(
            label = "Speed",
            value = speed,
            range = .5f..2f,
            enabled = true,
            unit = "×",
            onValueChange = { value -> speed = value }
        )
    }
}
