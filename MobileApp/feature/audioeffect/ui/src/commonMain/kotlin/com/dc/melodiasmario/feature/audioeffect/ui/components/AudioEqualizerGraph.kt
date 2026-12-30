package com.dc.melodiasmario.feature.audioeffect.ui.components

import androidx.compose.foundation.Canvas
import androidx.compose.foundation.gestures.detectTapGestures
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.material3.MaterialTheme
import androidx.compose.runtime.Composable
import androidx.compose.runtime.rememberUpdatedState
import androidx.compose.ui.Modifier
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.graphics.Path
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.tooling.preview.Preview
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MText
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioTheme
import com.dc.melodiasmario.core.model.audioeffect.EqualizerScale
import com.dc.melodiasmario.feature.audioeffect.generated.resources.Res
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_axis_high
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_axis_low
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_axis_middle
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_graph
import com.dc.melodiasmario.feature.audioeffect.generated.resources.audio_effects_eq_scale
import org.jetbrains.compose.resources.stringResource

/**
 * Plots all fifteen draft gains around a zero baseline; changes are visible before Apply.
 * The connected points describe EQ gain settings rather than measured audio or a frequency response simulation.
 * Pixel coordinates are calculated separately from theme, labels and Canvas drawing.
 */
@Composable
internal fun AudioEqualizerGraph(
    gains: List<Float>,
    selectedBand: Int,
    enabled: Boolean,
    onSelect: (index: Int) -> Unit,
    modifier: Modifier = Modifier
) {
    require(value = gains.size == EqualizerScale.frequenciesHz.size)
    val currentSelect = rememberUpdatedState(newValue = onSelect)
    val accent = MaterialTheme.colorScheme.secondary
    val marker = MaterialTheme.colorScheme.onSecondary
    val grid = MaterialTheme.colorScheme.outlineVariant
    val label = stringResource(resource = Res.string.audio_effects_eq_graph)

    Column(
        modifier = modifier,
        verticalArrangement = Arrangement.spacedBy(space = 4.dp)
    ) {
        Row(
            modifier = Modifier.fillMaxWidth(),
            horizontalArrangement = Arrangement.SpaceBetween
        ) {
            MText(text = label, fontSize = 10.sp)
            MText(text = stringResource(resource = Res.string.audio_effects_eq_scale), fontSize = 10.sp)
        }
        Canvas(
            modifier = Modifier.fillMaxWidth()
                .height(height = 128.dp)
                .pointerInput(enabled) {
                    if (enabled) {
                        detectTapGestures(onTap = { offset ->
                            currentSelect.value(bandAtPosition(x = offset.x, width = size.width))
                        })
                    }
                }
                .semantics { contentDescription = label }
        ) {
            val geometry = calculateEqualizerGeometry(
                gains = gains,
                canvasSize = size,
                insetPx = 9.dp.toPx(),
                maximumBarWidthPx = 12.dp.toPx(),
                minimumBarHeightPx = 1.dp.toPx()
            )
            val selected = geometry.points[selectedBand]
            drawLine(
                color = accent.copy(alpha = .14f),
                start = Offset(x = selected.x, y = 0f),
                end = Offset(x = selected.x, y = size.height),
                strokeWidth = size.width / gains.size
            )
            geometry.gridLineYs.forEach { gridLineY ->
                drawLine(
                    color = grid,
                    start = Offset(x = 0f, y = gridLineY),
                    end = Offset(x = size.width, y = gridLineY)
                )
            }
            val curve = Path()
            geometry.points.forEachIndexed { index, point ->
                val bar = geometry.bars[index]
                drawRect(color = accent.copy(alpha = .25f), topLeft = bar.topLeft, size = bar.size)

                when (index) {
                    0 -> curve.moveTo(x = point.x, y = point.y)
                    else -> curve.lineTo(x = point.x, y = point.y)
                }

                drawCircle(color = accent, radius = 2.dp.toPx(), center = point)
            }
            drawPath(path = curve, color = accent, style = Stroke(width = 2.dp.toPx()))
            drawCircle(color = accent, radius = 6.dp.toPx(), center = selected)
            drawCircle(color = marker, radius = 3.dp.toPx(), center = selected)
        }
        Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
            MText(text = stringResource(resource = Res.string.audio_effects_eq_axis_low), fontSize = 10.sp)
            MText(text = stringResource(resource = Res.string.audio_effects_eq_axis_middle), fontSize = 10.sp)
            MText(text = stringResource(resource = Res.string.audio_effects_eq_axis_high), fontSize = 10.sp)
        }
    }
}

@Preview(showBackground = true)
@Composable
private fun AudioEqualizerGraphPreview() {
    MelodiasMarioTheme {
        AudioEqualizerGraph(
            gains = listOf(4f, 8f, 8.5f, 6f, 4f, 2f, 0f, -2f, -4f, -6f, -4f, 0f, 2f, 4f, 6f),
            selectedBand = 2,
            enabled = true,
            onSelect = {}
        )
    }
}
