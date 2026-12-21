package com.dc.melodiasmario.core.presentation

import com.dc.melodiasmario.core.model.realtime.BotControlCommandRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEventNames
import com.dc.melodiasmario.core.model.realtime.RealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
import com.dc.melodiasmario.core.presentation.realtime.botCommandChanges
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Job
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.launch

/**
 * Subscribes to command events and forwards terminal outcomes for the selected guild.
 */
class BotCommandRealtimeObserver(
    private val coroutineScope: CoroutineScope,
    private val observeGuildRealtime: (guildId: String, topics: Set<RealtimeTopic>) -> Flow<RealtimeEvent>,
    private val onSucceeded: suspend (botControlCommandRealtimeEvent: BotControlCommandRealtimeEvent) -> Unit,
    private val onFailed: suspend (botControlCommandRealtimeEvent: BotControlCommandRealtimeEvent) -> Unit
) {
    private var job: Job? = null
    private var currentGuildId: String? = null

    /**
     * Starts bot command realtime observer for the supplied configuration.
     */
    fun start(guildId: String) {

        if (currentGuildId == guildId && job?.isActive == true) {
            return
        }

        currentGuildId = guildId
        job?.cancel()
        job = coroutineScope.launch {
            observeGuildRealtime(guildId, setOf(RealtimeTopic.Commands))
                .botCommandChanges()
                .collect { event ->

                    if (event.guildId == guildId) {
                        handle(event = event)
                    }
                }
        }
    }

    /**
     * Clears the state and resources owned by BotCommandRealtimeObserver.
     */
    fun clear() {
        job?.cancel()
        job = null
        currentGuildId = null
    }

    private suspend fun handle(event: BotControlCommandRealtimeEvent) {
        when (event.eventName) {
            MobileRealtimeEventNames.BotControlCommandSucceeded -> onSucceeded(event)

            MobileRealtimeEventNames.BotControlCommandFailed,
            MobileRealtimeEventNames.BotControlCommandInterrupted -> onFailed(event)
        }
    }
}
