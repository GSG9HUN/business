package com.dc.melodiasmario.feature.serversettings.presentation

import kotlin.test.Test

class ServerSettingsViewModelTest {

    @Test
    fun loadingGuildShowsConfirmedSettingsAndAvailableRoles() {
        throw NotImplementedError()
    }

    @Test
    fun readOnlyMemberCannotSubmitAnyPreferenceChange() {
        throw NotImplementedError()
    }

    @Test
    fun rapidRepeatedChangesSubmitOnlyOneCommandWhileLocked() {
        throw NotImplementedError()
    }

    @Test
    fun acceptedCommandDoesNotOptimisticallyChangeTheConfirmedToggle() {
        throw NotImplementedError()
    }

    @Test
    fun confirmedCommandRefreshesPreferencesBeforeFurtherEditing() {
        throw NotImplementedError()
    }

    @Test
    fun failedCommandPreservesPreviousSettingsAndReleasesTheLock() {
        throw NotImplementedError()
    }

    @Test
    fun timedOutCommandRefreshesStateWithoutAutomaticallyRetryingMutation() {
        throw NotImplementedError()
    }

    @Test
    fun changingGuildCancelsThePreviousGuildRequests() {
        throw NotImplementedError()
    }

    @Test
    fun clearingViewModelCancelsOwnedJobsAndCommandObservation() {
        throw NotImplementedError()
    }

    @Test
    fun rolePickerUsesDiscordIdentifiersAndCanClearTheSelection() {
        throw NotImplementedError()
    }
}
