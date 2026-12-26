package com.dc.melodiasmario.core.presentation.job

import kotlin.coroutines.AbstractCoroutineContextElement
import kotlin.coroutines.CoroutineContext
import kotlin.coroutines.cancellation.CancellationException
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.CoroutineStart
import kotlinx.coroutines.Job
import kotlinx.coroutines.currentCoroutineContext
import kotlinx.coroutines.isActive
import kotlinx.coroutines.launch

/**
 * Owns keyed operations on the serialized presentation dispatcher.
 */
class PresentationJobHandler<Key>(private val coroutineScope: CoroutineScope) {
    private val jobs = mutableMapOf<Key, Entry>()

    /**
     * Replaces the previous operation under the supplied key.
     */
    fun launchLatest(key: Key, operation: suspend CoroutineScope.() -> Unit) {
        cancel(key = key)

        val owner = OperationOwner()

        val job = coroutineScope.launch(
            context = owner,
            start = CoroutineStart.LAZY,
            block = operation
        )

        val entry = Entry(
            owner = owner,
            job = job
        )

        jobs[key] = entry

        job.invokeOnCompletion {
            if (jobs[key] === entry) {
                jobs.remove(key = key)
            }
        }

        job.start()
    }

    /**
     * Starts an operation only when the supplied key is idle.
     */
    fun launchIfIdle(key: Key, operation: suspend CoroutineScope.() -> Unit) {
        if (jobs[key]?.job?.isActive != true) {
            launchLatest(key = key, operation = operation)
        }
    }

    /**
     * Checks whether the calling coroutine still belongs
     * to an active presentation operation.
     */
    suspend fun isCurrent(): Boolean {
        val context = currentCoroutineContext()
        val owner = context[OperationOwner] ?: return false

        return context.isActive && jobs.values.any { entry -> entry.owner === owner && entry.job.isActive }
    }

    /**
     * Prevents cancelled or replaced operations from
     * publishing stale state or effects.
     */
    suspend fun ensureCurrent() {
        if (!isCurrent()) {
            throw CancellationException(message = "Presentation operation was cancelled or replaced", cause = null)
        }
    }

    /**
     * Invalidates ownership before executing cancellation handlers.
     */
    fun cancel(key: Key) {
        jobs.remove(key = key)?.job?.cancel()
    }

    /**
     * Releases every operation owned by this handler.
     */
    fun cancelAll() {
        val active = jobs.values.toList()

        jobs.clear()

        active.forEach { entry -> entry.job.cancel() }
    }

    private class Entry(
        val owner: OperationOwner,
        val job: Job
    )

    private class OperationOwner :
        AbstractCoroutineContextElement(OperationOwner) {

        companion object : CoroutineContext.Key<OperationOwner>
    }
}
