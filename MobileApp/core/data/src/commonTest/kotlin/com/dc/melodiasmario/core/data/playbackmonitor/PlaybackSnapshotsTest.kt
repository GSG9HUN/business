package com.dc.melodiasmario.core.data.playbackmonitor

import kotlin.test.Test

/** Planned behavior for independent playback streams. */
class PlaybackSnapshotsTest {

    @Test
    fun playbackKeepsQueueAndGuildMetadata() {
        throw NotImplementedError()
    }

    @Test
    fun emptyQueueReplacesPendingAndDisplayTracks() {
        throw NotImplementedError()
    }

    @Test
    fun lateRestReadKeepsSnapshotsReceivedDuringRequest() {
        throw NotImplementedError()
    }

    @Test
    fun duplicateAndOlderEventsDoNotRevertCurrentState() {
        throw NotImplementedError()
    }

    @Test
    fun differentStreamsWithSameTimestampAreBothApplied() {
        throw NotImplementedError()
    }

    @Test
    fun lateRestVolumeCannotOverwriteNewerVolumeEvent() {
        throw NotImplementedError()
    }

    @Test
    fun olderPlaybackCannotRegressTheVolume() {
        throw NotImplementedError()
    }

    @Test
    fun playbackResetReplacesThePreviousVolumeEpoch() {
        throw NotImplementedError()
    }
}
