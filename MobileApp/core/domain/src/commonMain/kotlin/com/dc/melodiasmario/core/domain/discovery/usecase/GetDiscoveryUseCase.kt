package com.dc.melodiasmario.core.domain.discovery.usecase

import com.dc.melodiasmario.core.common.Resource
import com.dc.melodiasmario.core.domain.discovery.DiscoveryRepository
import com.dc.melodiasmario.core.model.discovery.DiscoveryPage
import com.dc.melodiasmario.core.model.discovery.DiscoverySection
import kotlin.coroutines.cancellation.CancellationException
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.flow
import org.koin.core.annotation.Factory

/** Loads one discovery page in the authenticated guild context. */
@Factory
class GetDiscoveryUseCase(private val discoveryRepository: DiscoveryRepository) {

    /** Emits loading followed by success or error; coroutine cancellation is propagated. */
    operator fun invoke(guildId: String, section: DiscoverySection, page: Int = 1): Flow<Resource<DiscoveryPage>> = flow {
        emit(value = Resource.Loading)

        try {
            val result = discoveryRepository.load(guildId = guildId, section = section, page = page)
            emit(value = Resource.Success(data = result))
        } catch (cancellationException: CancellationException) {
            throw cancellationException
        } catch (exception: Exception) {
            emit(value = Resource.Error(error = exception))
        }
    }
}
