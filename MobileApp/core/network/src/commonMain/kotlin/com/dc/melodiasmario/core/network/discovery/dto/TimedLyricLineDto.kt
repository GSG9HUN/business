package com.dc.melodiasmario.core.network.discovery.dto

import com.dc.melodiasmario.core.model.discovery.TimedLyricLine
import kotlinx.serialization.Serializable

/**
 * A line returned by the lyrics endpoint.
 *
 * @property timestampMillis Start offset from the beginning of the track.
 * @property text Readable text for this timestamp.
 */
@Serializable
data class TimedLyricLineDto(val timestampMillis: Long, val text: String) {

    /** Preserves the provider's millisecond precision for highlighting. */
    fun toDomain(): TimedLyricLine = TimedLyricLine(timestampMillis = timestampMillis, text = text)
}
