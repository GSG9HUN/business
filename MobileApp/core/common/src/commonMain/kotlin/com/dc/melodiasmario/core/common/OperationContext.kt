package com.dc.melodiasmario.core.common

import kotlin.coroutines.AbstractCoroutineContextElement
import kotlin.coroutines.CoroutineContext
import kotlin.uuid.Uuid

/** One logical write across coroutine dispatchers and retries. Independent writes get fresh IDs. */
class OperationContext : AbstractCoroutineContextElement(Key) {
    /** Client-generated identifier for feedback correlation, independent of server command identity. */
    val operationId: String = Uuid.random().toString()

    /** Looks up the current write without depending on HTTP or UI types. */
    companion object Key : CoroutineContext.Key<OperationContext>
}
