package com.dc.melodiasmario.core.network.discovery.dto

import com.dc.melodiasmario.core.model.discovery.DiscoveryPage
import kotlinx.serialization.Serializable

/**
 * Discovery view response; absent fields belong to another view of the same API.
 *
 * @property tracks Recommendation or favorite results.
 * @property hasMore Whether another favorites page exists.
 * @property text Optional lyrics.
 * @property title Lyrics source title.
 * @property artist Lyrics source artist.
 * @property favoriteId Confirmed personal favorite identity.
 * @property trackUri Source identity for lyrics, recommendations or current-favorite status.
 * @property lines Optional synchronized lyrics, absent on older gateways.
 */
@Serializable
data class DiscoveryPageDto(
    val tracks: List<DiscoveryTrackDto> = emptyList(),
    val hasMore: Boolean = false,
    val text: String? = null,
    val title: String = "",
    val artist: String = "",
    val favoriteId: String? = null,
    val trackUri: String? = null,
    val lines: List<TimedLyricLineDto> = emptyList()
) {

    /** Maps the serialized response to the shared discovery model. */
    fun toDomain(): DiscoveryPage = DiscoveryPage(
        tracks = tracks.map { discoveryTrackDto -> discoveryTrackDto.toDomain() },
        hasMore = hasMore,
        text = text,
        title = title,
        artist = artist,
        favoriteId = favoriteId,
        trackUri = trackUri,
        lines = lines.map { lyricLine -> lyricLine.toDomain() }
    )
}
