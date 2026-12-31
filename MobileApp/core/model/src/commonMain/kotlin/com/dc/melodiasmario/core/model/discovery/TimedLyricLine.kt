package com.dc.melodiasmario.core.model.discovery

/**
 * One synchronized lyric line, including simultaneous voices grouped by the provider.
 *
 * @property timestampMillis Start offset from the beginning of the track in milliseconds.
 * @property text Complete text displayed for this offset.
 */
data class TimedLyricLine(val timestampMillis: Long, val text: String)
