package com.dc.melodiasmario.core.domain.realtime.usecase

import com.dc.melodiasmario.core.domain.realtime.RealtimeRepository
import com.dc.melodiasmario.core.model.realtime.RealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
import kotlinx.coroutines.flow.Flow
import org.koin.core.annotation.Factory

/**
 * Exposes observe guild realtime as a domain operation.
 */
@Factory
class ObserveGuildRealtimeUseCase(
    private val realtimeRepository: RealtimeRepository
) {
    /**
     * Observes the requested topics for the selected guild.
     */
    operator fun invoke(guildId: String, topics: Set<RealtimeTopic>): Flow<RealtimeEvent> {
        return realtimeRepository.observeGuildRealtime(guildId = guildId, topics = topics)
    }
}
