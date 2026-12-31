package com.dc.melodiasmario.feature.discovery.presentation

import com.dc.melodiasmario.core.model.discovery.TimedLyricLine
import kotlin.time.Clock
import kotlin.time.TimeSource
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.flow

/**
 * Local position anchor from the playback monitor, independent of the time the lyrics arrive.
 *
 * @property positionSeconds Last reported position, in whole seconds.
 * @property receivedAtMillis Local receipt time of that position, in epoch milliseconds.
 * @property advancing Whether the position should advance between monitor updates.
 */
data class LyricsPlayback(val positionSeconds: Int, val receivedAtMillis: Long, val advancing: Boolean) {

    /** Emits -1 before the first line and subsequently wakes only at the next line boundary. */
    fun activeLineIndices(lines: List<TimedLyricLine>): Flow<Int> = flow {
        val elapsedAtStart = if (advancing && receivedAtMillis > 0L) {
            (Clock.System.now().toEpochMilliseconds() - receivedAtMillis).coerceAtLeast(minimumValue = 0L)
        } else {
            0L
        }
        val startPosition = positionSeconds * MILLIS_PER_SECOND + elapsedAtStart
        val startedAt = TimeSource.Monotonic.markNow()

        while (true) {
            val position = startPosition + if (advancing) startedAt.elapsedNow().inWholeMilliseconds else 0L
            val match = lines.binarySearch { line -> line.timestampMillis.compareTo(other = position) }
            val activeIndex = if (match >= 0) match else -match - 2
            emit(value = activeIndex)

            if (!advancing || activeIndex == lines.lastIndex) {
                break
            }

            delay(timeMillis = lines[activeIndex + 1].timestampMillis - position)
        }
    }

    /** Shared conversion between provider offsets and whole-second playback commands. */
    internal companion object {

        /** Number of milliseconds represented by one seek unit. */
        const val MILLIS_PER_SECOND = 1_000L
    }
}
