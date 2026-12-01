package com.dc.melodiasmario.core.domain.discovery.usecase

import com.dc.melodiasmario.core.common.Resource
import com.dc.melodiasmario.core.domain.discovery.DiscoveryRepository
import kotlin.coroutines.cancellation.CancellationException
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.flow
import org.koin.core.annotation.Factory

/** Removes a personal favorite through the owner-scoped backend boundary. */
@Factory
class RemoveFavoriteUseCase(private val discoveryRepository: DiscoveryRepository) {

    /** Emits loading followed by success or error; coroutine cancellation is propagated. */
    operator fun invoke(guildId: String, favoriteId: String): Flow<Resource<Unit>> = flow {
        emit(value = Resource.Loading)

        try {
            discoveryRepository.remove(guildId = guildId, favoriteId = favoriteId)
            emit(value = Resource.Success(data = Unit))
        } catch (cancellationException: CancellationException) {
            throw cancellationException
        } catch (exception: Exception) {
            emit(value = Resource.Error(error = exception))
        }
    }
}
