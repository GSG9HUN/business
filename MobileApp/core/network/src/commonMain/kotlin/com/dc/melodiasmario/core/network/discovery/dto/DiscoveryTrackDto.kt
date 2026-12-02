package com.dc.melodiasmario.core.network.discovery.dto

import com.dc.melodiasmario.core.model.discovery.DiscoveryTrack
import kotlinx.serialization.Serializable

/**
 * A recommendation or favorite returned by the discovery API.
 *
 * @property id Personal favorite identifier or provider URI.
 * @property title Source title.
 * @property artist Source artist.
 * @property uri Canonical enqueue URI.
 * @property thumbnailUrl Optional source artwork.
 * @property durationSeconds Duration in whole seconds.
 */
@Serializable
data class DiscoveryTrackDto(
    val id: String,
    val title: String,
    val artist: String,
    val uri: String,
    val thumbnailUrl: String? = null,
    val durationSeconds: Int = 0
) {

    /** Maps transport metadata to the shared discovery model. */
    fun toDomain(): DiscoveryTrack = DiscoveryTrack(
        id = id,
        title = title,
        artist = artist,
        uri = uri,
        thumbnailUrl = thumbnailUrl,
        durationSeconds = durationSeconds
    )
}
