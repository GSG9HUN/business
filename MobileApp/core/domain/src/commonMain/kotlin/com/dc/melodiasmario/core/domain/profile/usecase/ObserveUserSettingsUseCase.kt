package com.dc.melodiasmario.core.domain.profile.usecase

import com.dc.melodiasmario.core.domain.profile.UserSettingsRepository
import com.dc.melodiasmario.core.model.settings.UserSettings
import kotlinx.coroutines.flow.StateFlow
import org.koin.core.annotation.Factory

/** Observes the current user preferences. */
@Factory
class ObserveUserSettingsUseCase(
    private val userSettingsRepository: UserSettingsRepository
) {

    /** Returns the observable user settings state. */
    operator fun invoke(): StateFlow<UserSettings> {
        return userSettingsRepository.settings
    }
}
