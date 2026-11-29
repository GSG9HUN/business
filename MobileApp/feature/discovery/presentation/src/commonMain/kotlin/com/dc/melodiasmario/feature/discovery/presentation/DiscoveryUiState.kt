package com.dc.melodiasmario.feature.discovery.presentation

import com.dc.melodiasmario.core.model.discovery.DiscoveryPage
import com.dc.melodiasmario.core.presentation.command.CommandUiState

/**
 * Immutable selected view, pagination and command state for discovery.
 *
 * @property section Selected discovery view.
 * @property content Loaded results for the selected view.
 * @property isLoading Whether the selected view is loading.
 * @property hasError Whether the last view request failed.
 * @property isCommandPending Whether a playback or favorite mutation is pending.
 * @property recommendationBanner Source context bound to the current recommendation request, or null.
 */
data class DiscoveryUiState(
    val section: String = "recommendations",
    val content: DiscoveryPage = DiscoveryPage(),
    val isLoading: Boolean = true,
    val hasError: Boolean = false,
    val isCommandPending: Boolean = false,
    val recommendationBanner: RecommendationBannerUiState? = null
) : CommandUiState<DiscoveryUiState> {

    /** Whether a foreground command owns the shared command lock. */
    override val isCommandInFlight: Boolean get() = isCommandPending

    override fun withCommandInFlight(isCommandInFlight: Boolean): DiscoveryUiState {
        return copy(isCommandPending = isCommandInFlight)
    }
}
