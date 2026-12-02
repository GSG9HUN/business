package com.dc.melodiasmario.core.domain.serversettings.usecase

import com.dc.melodiasmario.core.common.Resource
import com.dc.melodiasmario.core.domain.serversettings.ServerSettingsRepository
import com.dc.melodiasmario.core.model.serversettings.ServerSettings
import kotlin.coroutines.cancellation.CancellationException
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.flow
import org.koin.core.annotation.Factory

/** Coordinates authenticated server settings access using the shared Resource contract. */
@Factory
class GetServerSettingsUseCase(private val serverSettingsRepository: ServerSettingsRepository) {

    /** Emits loading and success or error while preserving coroutine cancellation. */
    operator fun invoke(guildId: String): Flow<Resource<ServerSettings>> = flow {
        emit(value = Resource.Loading)

        try {
            emit(value = Resource.Success(data = serverSettingsRepository.getServerSettings(guildId = guildId)))
        } catch (cancellationException: CancellationException) {
            throw cancellationException
        } catch (exception: Exception) {
            emit(value = Resource.Error(error = exception))
        }
    }
}
