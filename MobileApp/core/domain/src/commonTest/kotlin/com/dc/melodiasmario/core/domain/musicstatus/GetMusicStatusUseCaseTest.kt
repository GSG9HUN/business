package com.dc.melodiasmario.core.domain.musicstatus

import kotlin.test.Test

class GetMusicStatusUseCaseTest {

    @Test
    fun confirmedPreferencesAndSoundProduceACompleteStatus() {
        throw NotImplementedError()
    }

    @Test
    fun serverFailureEmitsErrorWithoutStartingAudioRead() {
        throw NotImplementedError()
    }

    @Test
    fun audioFailureEmitsErrorWithoutPublishingServerSettings() {
        throw NotImplementedError()
    }

    @Test
    fun coroutineCancellationIsPropagatedWithoutStartingTheNextRead() {
        throw NotImplementedError()
    }

    @Test
    fun missingConfirmedAudioSettingsEmitAnError() {
        throw NotImplementedError()
    }
}
