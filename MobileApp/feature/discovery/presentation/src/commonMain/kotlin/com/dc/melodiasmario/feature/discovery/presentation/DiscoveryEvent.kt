package com.dc.melodiasmario.feature.discovery.presentation

import com.dc.melodiasmario.core.model.discovery.DiscoverySection
import com.dc.melodiasmario.core.model.discovery.DiscoveryTrack

/** User intent handled independently of Compose. */
sealed interface DiscoveryEvent {

    /** Requests navigation back from the discovery header. */
    data object BackClicked : DiscoveryEvent

    /** Opens the read-only HTML-style music status panel. */
    data object MusicStatusClicked : DiscoveryEvent

    /** Dismisses music status without changing playback. */
    data object MusicStatusDismissed : DiscoveryEvent

    /** Opens the selected guild's independent music settings feature. */
    data object ServerSettingsClicked : DiscoveryEvent

    /** Opens the requested shortcut or restores the current section of an existing guild session. */
    data class LoadDiscovery(
        val guildId: String,
        val initialSection: DiscoverySection = DiscoverySection.Recommendations,
        val restoreSection: Boolean = false
    ) : DiscoveryEvent

    /** Requests the next track through the existing server-authorized playback command. */
    data object Skip : DiscoveryEvent

    /** Toggles the current guild playback through the existing command pipeline. */
    data object PlayPause : DiscoveryEvent

    /** Seeks to a lyric line only if the displayed playback attempt is still current. */
    data class SeekToLyric(val timestampMillis: Long, val expectedPlaybackOperationId: String) : DiscoveryEvent

    /** Selects one of the three discovery views. */
    data class SelectSection(val section: DiscoverySection) : DiscoveryEvent

    /** Retries or refreshes the selected view. */
    data object Refresh : DiscoveryEvent

    /** Loads the next personal-favorites page. */
    data object NextPage : DiscoveryEvent

    /** Submits an existing discovery result to the canonical queue command pipeline. */
    data class AddToQueue(val track: DiscoveryTrack) : DiscoveryEvent

    /** Removes a saved personal favorite. */
    data class RemoveFavorite(val favoriteId: String) : DiscoveryEvent
}
