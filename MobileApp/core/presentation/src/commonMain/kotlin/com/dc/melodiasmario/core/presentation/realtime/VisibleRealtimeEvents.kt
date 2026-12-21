package com.dc.melodiasmario.core.presentation.realtime

import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.buffer
import kotlinx.coroutines.flow.channelFlow
import kotlinx.coroutines.flow.collectLatest

/** Collects the upstream subscription only while its destination is visible. */
fun <T> Flow<T>.whileScreenVisible(isVisible: StateFlow<Boolean>): Flow<T> {
    val upstream = this

    return channelFlow {
        isVisible.collectLatest { visible ->

            visible.takeIf { it }
                ?.let {
                    upstream.collect { event -> send(element = event) }
                }

        }
    }.buffer(capacity = 0)
}
