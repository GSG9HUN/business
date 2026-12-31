package com.dc.melodiasmario.core.model.discovery

/**
 * Independently loaded discovery view.
 *
 * @property tracks Bounded recommendation or personal-favorite results.
 * @property hasMore Whether another favorites page can be requested.
 * @property text Provider lyrics; absent when no lyrics are available.
 * @property title Lyrics source title.
 * @property artist Lyrics source artist.
 * @property favoriteId Confirmed personal identity for the current source, or null.
 * @property trackUri Source URI for lyrics, recommendations or current-favorite state.
 * @property lines Chronological lyric lines, empty for plain text and other sections.
 */
data class DiscoveryPage(
    val tracks: List<DiscoveryTrack> = emptyList(),
    val hasMore: Boolean = false,
    val text: String? = null,
    val title: String = "",
    val artist: String = "",
    val favoriteId: String? = null,
    val trackUri: String? = null,
    val lines: List<TimedLyricLine> = emptyList()
)
