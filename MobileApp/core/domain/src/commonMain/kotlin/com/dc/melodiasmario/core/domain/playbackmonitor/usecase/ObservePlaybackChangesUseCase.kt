package com.dc.melodiasmario.core.domain.playbackmonitor.usecase

import com.dc.melodiasmario.core.domain.playbackmonitor.CurrentPlaybackMonitorRepository
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.filter
import kotlinx.coroutines.flow.map
import org.koin.core.annotation.Factory

/** Observes confirmed business operations for the visible guild. */
@Factory
class ObservePlaybackChangesUseCase(private val monitor: CurrentPlaybackMonitorRepository) {
    /** An observer never starts a playback monitor or a network read. */
    operator fun invoke(guildId: String): Flow<String> = monitor.changes
        .filter { event -> event.guildId == guildId }
        .map { event -> event.eventName }
}
