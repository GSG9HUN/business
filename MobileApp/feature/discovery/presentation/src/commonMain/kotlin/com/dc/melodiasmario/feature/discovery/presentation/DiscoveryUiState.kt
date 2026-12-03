package com.dc.melodiasmario.feature.discovery.presentation

import com.dc.melodiasmario.core.model.discovery.DiscoveryPage
import com.dc.melodiasmario.core.model.discovery.DiscoverySection
import com.dc.melodiasmario.core.presentation.command.CommandUiState
import com.dc.melodiasmario.core.presentation.music.state.MusicStatusUiState

/**
 * Immutable selected view, pagination and command state for discovery.
 *
 * @property section Selected discovery view.
 * @property content Loaded results for the selected view.
 * @property isLoading Whether the selected view is loading.
 * @property hasError Whether the last view request failed.
 * @property isCommandPending Whether a playback or favorite mutation is pending.
 * @property recommendationBanner Source context bound to the current recommendation request, or null.
 * @property showMusicStatus Whether the header music status panel is visible.
 * @property musicStatus Confirmed server and sound details for the info panel.
 * @property isMusicStatusLoading Whether read-only status details are being refreshed.
 */
data class DiscoveryUiState(
    val section: DiscoverySection = DiscoverySection.Recommendations,
    val content: DiscoveryPage = DiscoveryPage(),
    val isLoading: Boolean = true,
    val hasError: Boolean = false,
    val isCommandPending: Boolean = false,
    val recommendationBanner: RecommendationBannerUiState? = null,
    val showMusicStatus: Boolean = false,
    val musicStatus: MusicStatusUiState? = null,
    val isMusicStatusLoading: Boolean = false
) : CommandUiState<DiscoveryUiState> {

    /** Whether a foreground command owns the shared command lock. */
    override val isCommandInFlight: Boolean get() = isCommandPending

    override fun withCommandInFlight(isCommandInFlight: Boolean): DiscoveryUiState {
        return copy(isCommandPending = isCommandInFlight)
    }
}
