package com.dc.melodiasmario.core.presentation.realtime

import com.dc.melodiasmario.core.model.realtime.RealtimeConnectionState
import kotlinx.coroutines.currentCoroutineContext
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.collectLatest
import kotlinx.coroutines.flow.distinctUntilChanged
import kotlinx.coroutines.flow.map
import kotlinx.coroutines.isActive

/** Refreshes stale screen data while realtime delivery is unavailable. */
class RealtimeRefreshObserver(
    private val connectionState: StateFlow<RealtimeConnectionState>,
    private val refreshIntervalMillis: Long
) {

    init {
        require(value = refreshIntervalMillis > 0) {
            "Refresh interval must be positive"
        }
    }

    /** Polls during connection loss and refreshes once after recovery. */
    suspend fun observe(refresh: suspend () -> Unit) {
        var wasDisconnected = false

        connectionState.map { realtimeState ->
            realtimeState == RealtimeConnectionState.Connected
        }.distinctUntilChanged().collectLatest { isConnected ->
            when {
                isConnected && wasDisconnected -> {
                    refresh()
                    wasDisconnected = false
                }

                !isConnected -> {
                    wasDisconnected = true

                    while (currentCoroutineContext().isActive) {
                        delay(timeMillis = refreshIntervalMillis)
                        refresh()
                    }
                }
            }
        }
    }
}
