package com.dc.melodiasmario.core.realtime.screen

import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveGuildRealtimeUseCase
import com.dc.melodiasmario.core.model.realtime.BotControlCommandRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
import com.dc.melodiasmario.core.realtime.events.botCommandChanges
import kotlinx.coroutines.flow.Flow
import org.koin.core.annotation.Factory

/** Command completion remains active independently of destination visibility. */
@Factory
class CommandRealtime(
    private val guild: ObserveGuildRealtimeUseCase
) {
    /** Delivers every command transition, including outcomes arriving before HTTP acceptance. */
    fun events(guildId: String): Flow<BotControlCommandRealtimeEvent> {
        return guild(guildId = guildId, topics = setOf(RealtimeTopic.Commands))
            .botCommandChanges()
    }
}
