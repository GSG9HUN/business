package com.dc.melodiasmario.feature.currenttrack.presentation.state

/**
 * Confirmed personal favorite state for the displayed source.
 *
 * @property trackUri Source URI against which save requests are validated.
 * @property favoriteId Confirmed personal identity, or null when not saved.
 * @property isLoading Whether a status read or mutation is pending.
 * @property hasError Whether status must be refreshed before another mutation.
 */
data class CurrentTrackFavoriteUiState(
    val trackUri: String? = null,
    val favoriteId: String? = null,
    val isLoading: Boolean = false,
    val hasError: Boolean = false
)
