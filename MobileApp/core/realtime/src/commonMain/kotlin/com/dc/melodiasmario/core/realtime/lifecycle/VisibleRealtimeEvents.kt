package com.dc.melodiasmario.core.realtime.lifecycle

import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.buffer
import kotlinx.coroutines.flow.channelFlow
import kotlinx.coroutines.flow.collectLatest
import kotlinx.coroutines.flow.filter

/** Cancels upstream work when hidden. Place waits before this operator and UI actions directly after it. */
internal fun <T> Flow<T>.whileScreenVisible(isVisible: StateFlow<Boolean>): Flow<T> {
    val upstream = this

    return channelFlow {
        isVisible.collectLatest { visible ->
            if (visible) {
                upstream.collect { event -> send(element = event) }
            }
        }
    }.buffer(capacity = 0)
        .filter { isVisible.value }
}
