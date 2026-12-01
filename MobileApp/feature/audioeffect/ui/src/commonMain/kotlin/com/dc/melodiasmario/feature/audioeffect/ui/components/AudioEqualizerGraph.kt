package com.dc.melodiasmario.feature.audioeffect.ui.components

import androidx.compose.foundation.Canvas
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.material3.MaterialTheme
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.graphics.Path
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.tooling.preview.Preview
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MText
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioTheme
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
internal fun AudioEqualizerGraph(gains: List<Int>, modifier: Modifier = Modifier) {
    require(value = gains.size == 15)
    val accent = MaterialTheme.colorScheme.secondary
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
            MText(text = stringResource(resource = Res.string.audio_effects_eq_scale), fontSize = 8.sp)
        }
        Canvas(
            modifier = Modifier.fillMaxWidth()
                .height(height = 100.dp)
                .semantics { contentDescription = label }
        ) {
            val geometry = calculateEqualizerGeometry(
                gains = gains,
                canvasSize = size,
                insetPx = 5.dp.toPx(),
                maximumBarWidthPx = 12.dp.toPx(),
                minimumBarHeightPx = 1.dp.toPx()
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

                if (index == 0) {
                    curve.moveTo(x = point.x, y = point.y)
                } else {
                    curve.lineTo(x = point.x, y = point.y)
                }

                drawCircle(color = accent, radius = 2.dp.toPx(), center = point)
            }
            drawPath(path = curve, color = accent, style = Stroke(width = 1.5.dp.toPx()))
        }
        Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
            MText(text = stringResource(resource = Res.string.audio_effects_eq_axis_low), fontSize = 8.sp)
            MText(text = stringResource(resource = Res.string.audio_effects_eq_axis_middle), fontSize = 8.sp)
            MText(text = stringResource(resource = Res.string.audio_effects_eq_axis_high), fontSize = 8.sp)
        }
    }
}

@Preview(showBackground = true)
@Composable
private fun AudioEqualizerGraphPreview() {
    MelodiasMarioTheme {
        AudioEqualizerGraph(gains = listOf(4, 8, 8, 6, 4, 2, 0, -2, -4, -6, -4, 0, 2, 4, 6))
    }
}
