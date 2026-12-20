package com.dc.melodiasmario.core.presentation.realtime

import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.collectLatest

/**
 * Runs fallback synchronization only while the screen is visible.
 * Requests a fresh snapshot after returning to an existing screen.
 */
suspend fun RealtimeRefreshObserver.observeWhileVisible(
    isVisible: StateFlow<Boolean>,
    refresh: suspend () -> Unit
) {
    var hasBeenVisible = false

    isVisible.collectLatest { visible ->
        if (visible) {
            if (hasBeenVisible) {
                refresh()
            }

            hasBeenVisible = true

            observe(refresh = refresh)
        }
    }
}
