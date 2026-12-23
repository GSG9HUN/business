package com.dc.melodiasmario.core.realtime.session

import kotlin.test.Test

/** Planned behavior for RealtimeRevisions. */
class RealtimeRevisionsTest {

    @Test
    fun rejectsRepeatedAndOlderVersionsOfTheSameStream() {
        throw NotImplementedError()
    }

    @Test
    fun allowsIndependentStreamsAtTheSameVersion() {
        throw NotImplementedError()
    }

    @Test
    fun resetCanReplaceAHigherRevisionAfterRestore() {
        throw NotImplementedError()
    }

    @Test
    fun newSessionDoesNotInheritThePreviousWatermark() {
        throw NotImplementedError()
    }

    @Test
    fun volumeDoesNotAdvanceThePlaybackWatermark() {
        throw NotImplementedError()
    }

    @Test
    fun playbackAlreadyCoversTheSameVolumeRevision() {
        throw NotImplementedError()
    }
}
