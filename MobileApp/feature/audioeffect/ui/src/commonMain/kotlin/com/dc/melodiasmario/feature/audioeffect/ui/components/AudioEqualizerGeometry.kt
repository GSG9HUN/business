package com.dc.melodiasmario.feature.audioeffect.ui.components

import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Rect
import androidx.compose.ui.geometry.Size
import com.dc.melodiasmario.core.model.audioeffect.EqualizerScale
import kotlin.math.abs
import kotlin.math.min

/**
 * Pixel geometry for the equalizer plot, independent of rendering and theme.
 * @property gridLineYs Vertical coordinates of the three full-width horizontal grid lines.
 * @property points Ordered centers of the fifteen band markers.
 * @property bars Ordered bar rectangles corresponding to the same band indices as points.
 */
internal data class AudioEqualizerGeometry(
    val gridLineYs: List<Float>,
    val points: List<Offset>,
    val bars: List<Rect>
)

/**
 * Calculates the existing centered-band plot with clamped half-decibel gains.
 * @param gains Exactly fifteen gains, clamped to -12..12 dB for display.
 * @param canvasSize Available drawing size in pixels.
 * @param insetPx Vertical plot inset in pixels.
 * @param maximumBarWidthPx Maximum band-bar width in pixels.
 * @param minimumBarHeightPx Minimum visible bar height in pixels, including neutral bands.
 * @throws IllegalArgumentException If the gain count is not fifteen.
 */
internal fun calculateEqualizerGeometry(
    gains: List<Float>,
    canvasSize: Size,
    insetPx: Float,
    maximumBarWidthPx: Float,
    minimumBarHeightPx: Float
): AudioEqualizerGeometry {
    require(value = gains.size == EqualizerScale.frequenciesHz.size)
    val plotHeight = canvasSize.height - insetPx * 2
    val baseline = canvasSize.height / 2
    val step = canvasSize.width / gains.size
    val barWidth = min(a = step * BAR_WIDTH_FRACTION, b = maximumBarWidthPx)
    val points = gains.mapIndexed { index, gain ->
        Offset(
            x = step * (index + .5f),
            y = baseline - gain.coerceIn(range = EqualizerScale.MIN_DB..EqualizerScale.MAX_DB) * plotHeight / GAIN_RANGE_DB
        )
    }
    val bars = points.map { point ->
        val left = point.x - barWidth / 2
        val top = min(a = baseline, b = point.y)
        val barHeight = abs(x = baseline - point.y).coerceAtLeast(minimumValue = minimumBarHeightPx)

        Rect(left = left, top = top, right = left + barWidth, bottom = top + barHeight)
    }
    return AudioEqualizerGeometry(
        gridLineYs = listOf(0f, .5f, 1f).map { fraction -> insetPx + plotHeight * fraction },
        points = points,
        bars = bars
    )
}

private const val GAIN_RANGE_DB = EqualizerScale.MAX_DB - EqualizerScale.MIN_DB
private const val BAR_WIDTH_FRACTION = .55f

/** Uses the same centered columns for pointer hit testing as the rendered graph. */
internal fun bandAtPosition(x: Float, width: Int): Int {
    val bands = EqualizerScale.frequenciesHz
    return (x * bands.size / width.coerceAtLeast(minimumValue = 1)).toInt().coerceIn(range = bands.indices)
}
