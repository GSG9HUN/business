package com.dc.melodiasmario.core.domain.realtime.usecase

import com.dc.melodiasmario.core.domain.realtime.RealtimeRepository
import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
import com.dc.melodiasmario.core.model.realtime.UserRealtimeEvent
import kotlinx.coroutines.flow.Flow
import org.koin.core.annotation.Factory

/** Observes account-scoped realtime notifications. */
@Factory
class ObserveUserRealtimeUseCase(
    private val realtimeRepository: RealtimeRepository
) {

    /** Returns events belonging to the authenticated user. */
    operator fun invoke(topic: RealtimeTopic): Flow<UserRealtimeEvent> {
        return realtimeRepository.observeUserRealtime(topic = topic)
    }
}
