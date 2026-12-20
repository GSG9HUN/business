package com.dc.melodiasmario.core.domain.profile.usecase

import com.dc.melodiasmario.core.common.Resource
import com.dc.melodiasmario.core.domain.profile.UserSettingsRepository
import kotlin.coroutines.cancellation.CancellationException
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.flow
import org.koin.core.annotation.Factory

/** Restores locally persisted application preferences. */
@Factory
class RestoreUserSettingsUseCase(
    private val userSettingsRepository: UserSettingsRepository
) {

    /** Loads persisted settings into the active settings store. */
    operator fun invoke(): Flow<Resource<Unit>> = flow {
        emit(value = Resource.Loading)

        try {
            userSettingsRepository.restoreSettings()

            emit(value = Resource.Success(data = Unit))
        } catch (error: CancellationException) {
            throw error
        } catch (error: Exception) {
            emit(value = Resource.Error(error = error))
        }
    }
}
