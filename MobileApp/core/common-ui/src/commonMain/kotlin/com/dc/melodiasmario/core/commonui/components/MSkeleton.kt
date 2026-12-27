package com.dc.melodiasmario.core.commonui.components

import androidx.compose.animation.core.FastOutSlowInEasing
import androidx.compose.animation.core.RepeatMode
import androidx.compose.animation.core.animateFloat
import androidx.compose.animation.core.infiniteRepeatable
import androidx.compose.animation.core.rememberInfiniteTransition
import androidx.compose.animation.core.tween
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.BoxScope
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.MaterialTheme
import androidx.compose.runtime.Composable
import androidx.compose.runtime.State
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.draw.drawBehind
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.luminance
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp

/**
 * Creates a shared animation for skeleton placeholders.
 */
@Composable
fun rememberSkeletonProgress(): State<Float> {
    val transition = rememberInfiniteTransition(label = "SkeletonTransition")

    return transition.animateFloat(
        initialValue = -1f,
        targetValue = 2f,
        animationSpec = infiniteRepeatable(
            animation = tween(
                durationMillis = 1650,
                easing = FastOutSlowInEasing
            ),
            repeatMode = RepeatMode.Restart
        ),
        label = "SkeletonProgress"
    )
}

/**
 * Displays an animated loading placeholder.
 */
@Composable
fun MSkeleton(
    progress: State<Float>,
    modifier: Modifier = Modifier,
    cornerRadius: Dp = 9.dp,
    containerColor: Color = Color.Unspecified,
    content: @Composable BoxScope.() -> Unit = {}
) {
    val colors = MaterialTheme.colorScheme
    val isDark = colors.surface.luminance() < 0.5f

    val backgroundColor = when {
        containerColor != Color.Unspecified -> containerColor
        isDark -> Color(0xFF2C3548)
        else -> Color(0xFFE2E7EF)
    }

    val highlightColor = if (isDark) {
        Color(0xFF445374).copy(alpha = 0.48f)
    } else {
        Color.White.copy(alpha = 0.65f)
    }

    Box(
        modifier = modifier
            .clip(shape = RoundedCornerShape(size = cornerRadius))
            .drawBehind {
                drawRect(color = backgroundColor)

                val offset = size.width * progress.value
                val highlightWidth = size.width * 0.75f

                drawRect(
                    brush = Brush.linearGradient(
                        colors = listOf(
                            Color.Transparent,
                            highlightColor,
                            Color.Transparent
                        ),
                        start = Offset(
                            x = offset - highlightWidth,
                            y = 0f
                        ),
                        end = Offset(
                            x = offset + highlightWidth,
                            y = size.height * 0.25f
                        )
                    )
                )
            },
        content = content
    )
}
