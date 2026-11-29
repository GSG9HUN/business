package com.dc.melodiasmario.feature.discovery.presentation

/**
 * Playback metadata captured for the source of one recommendation request.
 *
 * @property sourceTrackUri Canonical URI that must match the recommendation response.
 * @property sourceTrackTitle Display title used to explain the recommendation context.
 * @property sourceArtworkUrl Optional artwork from the captured playback source.
 */
data class RecommendationBannerUiState(
    val sourceTrackUri: String,
    val sourceTrackTitle: String,
    val sourceArtworkUrl: String?
)
