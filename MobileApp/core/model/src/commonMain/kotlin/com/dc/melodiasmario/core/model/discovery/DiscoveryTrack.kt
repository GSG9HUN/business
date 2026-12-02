package com.dc.melodiasmario.core.model.discovery

/**
 * Displayable discovery result without encoded source data.
 *
 * @property id Owner-scoped favorite ID or provider result URI.
 * @property title Display title supplied by the source.
 * @property artist Display artist supplied by the source.
 * @property uri Canonical music URI accepted by the existing enqueue pipeline.
 * @property thumbnailUrl Optional source artwork.
 * @property durationSeconds Nonnegative whole-second duration.
 */
data class DiscoveryTrack(
    val id: String,
    val title: String,
    val artist: String,
    val uri: String,
    val thumbnailUrl: String?,
    val durationSeconds: Int
)
