package com.dc.melodiasmario.core.domain.realtime.usecase

import com.dc.melodiasmario.core.domain.realtime.RealtimeRepository
import com.dc.melodiasmario.core.model.realtime.PlaylistRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
import com.dc.melodiasmario.core.model.realtime.VersionedRealtimeEvent
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.emptyFlow
import kotlinx.coroutines.flow.filterNot
import kotlinx.coroutines.flow.flow
import kotlinx.coroutines.flow.map
import kotlinx.coroutines.flow.merge
import org.koin.core.annotation.Factory

/** Observes accepted changes through the same authenticated session as the screens. */
@Factory
class ObserveRealtimeNoticesUseCase(private val repository: RealtimeRepository) {
    /** A route without a guild only receives account notifications. */
    operator fun invoke(guildId: String?): Flow<String> = merge(
        guildChanges(guildId = guildId),
        userChanges(topic = RealtimeTopic.Favorites),
        userChanges(topic = RealtimeTopic.Guilds)
    )

    private fun userChanges(topic: RealtimeTopic): Flow<String> =
        repository.observeUserRealtime(topic = topic)
            .filterNot { event -> event.reset }
            .map { event -> event.eventName }

    private fun guildChanges(guildId: String?): Flow<String> {
        if (guildId == null) {
            return emptyFlow()
        }

        return flow {
            var playlistVersion: Long? = null

            repository.observeGuildRealtime(guildId = guildId, topics = guildTopics).collect { event ->
                if (event.guildId != guildId) {
                    return@collect
                }

                when (event) {
                    is VersionedRealtimeEvent -> if (event.reset) {
                        return@collect
                    }

                    is PlaylistRealtimeEvent -> {
                        val previous = playlistVersion

                        if (event.playlistId == "*") {
                            playlistVersion = event.version
                            return@collect
                        }

                        if (previous != null && event.version <= previous) {
                            return@collect
                        }

                        playlistVersion = event.version
                    }
                    else -> return@collect
                }

                emit(value = event.eventName)
            }
        }
    }

    private companion object {
        // Command progress and failures belong to the initiating feature.
        val guildTopics = setOf(
            RealtimeTopic.Playback,
            RealtimeTopic.Volume,
            RealtimeTopic.Queue,
            RealtimeTopic.BotStatus,
            RealtimeTopic.AudioEffects,
            RealtimeTopic.Settings,
            RealtimeTopic.Playlists
        )
    }
}
