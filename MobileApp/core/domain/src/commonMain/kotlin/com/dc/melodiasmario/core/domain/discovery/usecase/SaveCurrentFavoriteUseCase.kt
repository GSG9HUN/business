package com.dc.melodiasmario.core.domain.discovery.usecase

import com.dc.melodiasmario.core.common.Resource
import com.dc.melodiasmario.core.domain.discovery.DiscoveryRepository
import com.dc.melodiasmario.core.model.discovery.DiscoveryPage
import kotlin.coroutines.cancellation.CancellationException
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.flow
import org.koin.core.annotation.Factory

/** Saves the expected current source and returns confirmed personal identity. */
@Factory
class SaveCurrentFavoriteUseCase(private val discoveryRepository: DiscoveryRepository) {

    /** Emits loading followed by success or error; coroutine cancellation is propagated. */
    operator fun invoke(guildId: String, expectedUri: String): Flow<Resource<DiscoveryPage>> = flow {
        emit(value = Resource.Loading)

        try {
            val result = discoveryRepository.saveCurrent(guildId = guildId, expectedUri = expectedUri)
            emit(value = Resource.Success(data = result))
        } catch (cancellationException: CancellationException) {
            throw cancellationException
        } catch (exception: Exception) {
            emit(value = Resource.Error(error = exception))
        }
    }
}
