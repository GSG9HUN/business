package com.dc.melodiasmario.feature.discovery.ui.components

import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Surface
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.alpha
import androidx.compose.ui.draw.blur
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.tooling.preview.Preview
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.dc.melodiasmario.core.commonui.components.MArtwork
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MText
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioTheme
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioThemeMode
import com.dc.melodiasmario.feature.discovery.generated.resources.Res
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_banner_after
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_banner_description
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_banner_heading
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_banner_loading
import com.dc.melodiasmario.feature.discovery.presentation.RecommendationBannerUiState
import org.jetbrains.compose.resources.stringResource

/**
 * Explains the source of the recommendations using captured playback artwork and theme colors.
 * The card is informational; loading uses a placeholder and artwork remains decorative.
 */
@Composable
internal fun RecommendationBanner(
    recommendationBannerUiState: RecommendationBannerUiState,
    isLoading: Boolean,
    modifier: Modifier = Modifier
) {
    val loadingDescription = stringResource(resource = Res.string.discovery_banner_loading)
    val foreground = MaterialTheme.colorScheme.onSecondaryContainer
    val secondaryContainer = MaterialTheme.colorScheme.secondaryContainer
    val primaryContainer = MaterialTheme.colorScheme.primaryContainer
    Surface(
        modifier = modifier.semantics(mergeDescendants = true) {
            if (isLoading) {
                contentDescription = loadingDescription
            }
        },
        shape = RoundedCornerShape(size = 20.dp),
        color = secondaryContainer
    ) {
        Box(
            modifier = Modifier.fillMaxWidth()
                .heightIn(min = 144.dp)
        ) {
            if (!isLoading && !recommendationBannerUiState.sourceArtworkUrl.isNullOrBlank()) {
                MArtwork(
                    imageUrl = recommendationBannerUiState.sourceArtworkUrl,
                    modifier = Modifier.matchParentSize()
                        .alpha(alpha = 0.4f)
                        .blur(radius = 18.dp)
                )
            }

            Box(
                modifier = Modifier.matchParentSize()
                    .background(
                        brush = Brush.horizontalGradient(
                            colors = listOf(secondaryContainer.copy(alpha = 0.98f), primaryContainer.copy(alpha = 0.65f))
                        )
                    )
            )
            Column(
                modifier = Modifier.padding(all = 20.dp),
                verticalArrangement = Arrangement.spacedBy(space = 10.dp)
            ) {
                if (isLoading) {
                    listOf(0.45f to 12.dp, 0.75f to 26.dp, 0.9f to 14.dp).forEach { placeholder ->
                        Box(
                            modifier = Modifier.fillMaxWidth(fraction = placeholder.first)
                                .height(height = placeholder.second)
                                .background(
                                    color = foreground.copy(alpha = 0.12f),
                                    shape = RoundedCornerShape(size = 4.dp)
                                )
                        )
                    }
                } else {
                    MText(
                        textAlign = TextAlign.Start,
                        text = stringResource(
                            resource = Res.string.discovery_banner_after,
                            formatArgs = arrayOf(recommendationBannerUiState.sourceTrackTitle)
                        ).uppercase(),
                        color = foreground,
                        fontSize = 9.sp,
                        style = TextStyle(letterSpacing = 1.4.sp),
                        maxLines = 1,
                        overflow = TextOverflow.Ellipsis
                    )
                    MText(
                        textAlign = TextAlign.Start,
                        text = stringResource(resource = Res.string.discovery_banner_heading),
                        color = foreground,
                        fontSize = 24.sp,
                        lineHeight = 28.sp,
                        fontWeight = FontWeight.Bold
                    )
                    MText(
                        textAlign = TextAlign.Start,
                        text = stringResource(resource = Res.string.discovery_banner_description),
                        color = foreground.copy(alpha = 0.85f),
                        fontSize = 11.sp,
                        lineHeight = 16.sp
                    )
                }
            }
        }
    }
}

@Preview(showBackground = true)
@Composable
private fun RecommendationBannerPreview() {
    MelodiasMarioTheme(themeMode = MelodiasMarioThemeMode.Dark) {
        RecommendationBanner(
            recommendationBannerUiState = RecommendationBannerUiState(
                sourceTrackUri = "preview:nightcall",
                sourceTrackTitle = "Nightcall",
                sourceArtworkUrl = null
            ),
            isLoading = false
        )
    }
}

@Preview(showBackground = true)
@Composable
private fun RecommendationBannerLoadingPreview() {
    MelodiasMarioTheme(themeMode = MelodiasMarioThemeMode.Light) {
        RecommendationBanner(
            recommendationBannerUiState = RecommendationBannerUiState(
                sourceTrackUri = "preview:nightcall",
                sourceTrackTitle = "Nightcall",
                sourceArtworkUrl = null
            ),
            isLoading = true
        )
    }
}
