package com.dc.melodiasmario.core.realtime.lifecycle

import com.dc.melodiasmario.core.model.realtime.RealtimeConnectionState
import kotlinx.coroutines.currentCoroutineContext
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.collectLatest
import kotlinx.coroutines.flow.distinctUntilChanged
import kotlinx.coroutines.flow.map
import kotlinx.coroutines.isActive

/** Refreshes stale screen data while realtime delivery is unavailable. */
class RealtimeRefreshObserver internal constructor(
    private val connectionState: StateFlow<RealtimeConnectionState>,
    private val refreshIntervalMillis: Long,
    private val refreshOnReconnect: Boolean = true
) {

    init {
        require(value = refreshIntervalMillis > 0) {
            "Refresh interval must be positive"
        }
    }

    /** Polls while offline. Streams with a gateway catch-up event can skip the recovery read. */
    suspend fun observe(
        onReconnect: (suspend () -> Unit)? = null,
        onConnectionChanged: (connected: Boolean) -> Unit = { },
        refresh: suspend () -> Unit
    ) {
        var wasDisconnected = false

        connectionState.map { realtimeState ->
            realtimeState == RealtimeConnectionState.Connected
        }.distinctUntilChanged().collectLatest { isConnected ->
            onConnectionChanged(isConnected)

            when {
                isConnected && wasDisconnected -> {
                    wasDisconnected = false

                    if (refreshOnReconnect) {
                        (onReconnect ?: refresh).invoke()
                    }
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

    /**
     * Runs fallback synchronization only while the screen is visible.
     * Requests a fresh snapshot after returning to an existing screen.
     */
    suspend fun observeWhileVisible(
        isVisible: StateFlow<Boolean>,
        onReconnect: (suspend () -> Unit)? = null,
        refresh: suspend () -> Unit
    ) {
        var hasBeenVisible = false

        isVisible.collectLatest { visible ->
            if (!visible) {
                return@collectLatest
            }

            if (hasBeenVisible) {
                refresh()
            }

            hasBeenVisible = true

            observe(onReconnect = onReconnect, refresh = refresh)
        }
    }
}
