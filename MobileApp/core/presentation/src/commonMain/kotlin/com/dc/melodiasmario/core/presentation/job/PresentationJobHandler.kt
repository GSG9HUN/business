package com.dc.melodiasmario.core.presentation.job

import kotlin.coroutines.cancellation.CancellationException
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.CoroutineStart
import kotlinx.coroutines.Job
import kotlinx.coroutines.currentCoroutineContext
import kotlinx.coroutines.isActive
import kotlinx.coroutines.launch

/**
 * Owns keyed jobs in an existing lifecycle scope.
 * Call from the scope's serialized dispatcher. Identity checks replace per-request generation counters.
 */
class PresentationJobHandler<Key>(private val coroutineScope: CoroutineScope) {
    private val jobs = mutableMapOf<Key, Job>()

    /** Replaces only this key's previous job. */
    fun launchLatest(key: Key, operation: suspend CoroutineScope.() -> Unit) {
        cancel(key = key)
        val job = coroutineScope.launch(start = CoroutineStart.LAZY, block = operation)
        jobs[key] = job
        job.invokeOnCompletion {
            if (jobs[key] === job) {
                jobs.remove(key = key)
            }
        }
        job.start()
    }

    /** Starts long-lived work only once, retaining an already-active job for this key. */
    fun launchIfIdle(key: Key, operation: suspend CoroutineScope.() -> Unit) {
        if (jobs[key]?.isActive != true) {
            launchLatest(key = key, operation = operation)
        }
    }

    /** Reports whether the calling coroutine is still an active job owned by this handler. */
    suspend fun isCurrent(): Boolean {
        val coroutineContext = currentCoroutineContext()
        return coroutineContext.isActive && jobs.values.any { activeJob -> activeJob === coroutineContext[Job] }
    }

    /** Stops a cancelled or replaced operation before it can commit state or effects. */
    suspend fun ensureCurrent() {
        if (!isCurrent()) {
            throw CancellationException(message = "Presentation operation was cancelled or replaced", cause = null)
        }
    }

    /** Cancels only this key's work and invalidates its ability to commit updates. */
    fun cancel(key: Key) {
        jobs.remove(key = key)?.cancel()
    }

    /** Cancels all owned work while preserving the injected lifecycle scope. */
    fun cancelAll() {
        val activeJobs = jobs.values.toList()
        jobs.clear()
        activeJobs.forEach { activeJob -> activeJob.cancel() }
    }
}
