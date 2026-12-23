package com.dc.melodiasmario.core.data.audioeffect

import com.dc.melodiasmario.core.data.auth.AuthSessionMemoryCache
import com.dc.melodiasmario.core.domain.auth.SessionFailure
import com.dc.melodiasmario.core.model.audioeffect.AudioEffectsSnapshot
import kotlin.coroutines.cancellation.CancellationException
import kotlinx.coroutines.CompletableDeferred
import kotlinx.coroutines.NonCancellable
import kotlinx.coroutines.currentCoroutineContext
import kotlinx.coroutines.ensureActive
import kotlinx.coroutines.sync.Mutex
import kotlinx.coroutines.sync.withLock
import kotlinx.coroutines.withContext
import org.koin.core.annotation.Single

/** Shares overlapping reads only. Completed responses and editable drafts are never cached here. */
@Single
class ConfirmedAudioEffectsReads(private val sessions: AuthSessionMemoryCache) {
    private val mutex = Mutex()
    private val active = mutableMapOf<AudioEffectsReadKey, CompletableDeferred<AudioEffectsSnapshot?>>()

    /** Detach all pages before forwarding a guild invalidation to the screen observers. */
    suspend fun invalidate(guildId: String) {
        mutex.withLock {
            active.keys.removeAll { key -> key.guildId == guildId }
        }
    }

    /** If the initiating screen disappears, a remaining observer takes over the read. */
    suspend fun read(
        guildId: String,
        page: Int,
        forceRefresh: Boolean,
        load: suspend () -> AudioEffectsSnapshot
    ): AudioEffectsSnapshot {
        val key = AudioEffectsReadKey(generation = sessions.generation.value, guildId = guildId, page = page)
        while (true) {
            checkSession(key = key)
            val candidate = CompletableDeferred<AudioEffectsSnapshot?>()
            val shared = mutex.withLock {
                if (forceRefresh) {
                    active.remove(key = key)
                }
                active.getOrPut(key = key) { candidate }
            }

            if (shared !== candidate) {
                val snapshot = shared.await() ?: continue
                checkSession(key = key)
                return snapshot
            }

            try {
                checkSession(key = key)
                val snapshot = load()
                checkSession(key = key)
                candidate.complete(value = snapshot)
                return snapshot
            } catch (cancelled: CancellationException) {
                candidate.complete(value = null)
                throw cancelled
            } catch (failure: Throwable) {
                candidate.completeExceptionally(exception = failure)
                throw failure
            } finally {
                withContext(context = NonCancellable) {
                    mutex.withLock {
                        if (active[key] === candidate) {
                            active.remove(key = key)
                        }
                    }
                }
            }
        }
    }

    private suspend fun checkSession(key: AudioEffectsReadKey) {
        currentCoroutineContext().ensureActive()
        if (sessions.generation.value != key.generation) {
            throw SessionFailure.Changed()
        }
    }
}
