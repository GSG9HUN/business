package com.dc.melodiasmario.core.domain.auth.usecase

import kotlinx.coroutines.channels.Channel
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.SharedFlow
import kotlinx.coroutines.flow.asSharedFlow
import kotlinx.coroutines.flow.receiveAsFlow
import org.koin.core.annotation.Single

/**
 * Provides auth deep link dispatcher for the usecase layer.
 */
@Single
class AuthDeepLinkDispatcher {
    private val pending = Channel<String>(capacity = Channel.CONFLATED)
    /**
     * Tickets exposed by auth deep link dispatcher.
     */
    val tickets = pending.receiveAsFlow()

    /**
     * Forwards an authentication ticket to active session observers.
     */
    fun dispatchTicket(ticket: String) {
        if (ticket.isNotBlank()) {
            pending.trySend(ticket)
        }
    }
}
