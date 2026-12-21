package com.dc.melodiasmario.core.data.auth

import com.dc.melodiasmario.core.domain.auth.SecureAuthSessionStorage
import com.dc.melodiasmario.core.domain.auth.SessionFailure
import com.dc.melodiasmario.core.model.auth.AuthSession
import kotlinx.coroutines.sync.Mutex
import org.koin.core.annotation.Single
import kotlin.coroutines.cancellation.CancellationException
import kotlinx.coroutines.sync.withLock
import kotlinx.coroutines.NonCancellable
import kotlinx.coroutines.withContext
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.asStateFlow

@Single
class AuthSessionMemoryCache {
    private val mutex = Mutex()
    private var cachedSession: AuthSession? = null
    private val epoch = MutableStateFlow(0L)

    val generation = epoch.asStateFlow()

    suspend fun getOrLoad(loadSession: suspend () -> AuthSession?): AuthSession? =
        mutex.withLock {
            cachedSession ?: storageCall { loadSession() }?.also { cachedSession = it }
        }

    internal suspend fun saveIfCurrent(
        expected: Long,
        storage: SecureAuthSessionStorage,
        session: AuthSession,
        newAccount: Boolean
    )  = mutex.withLock {
        if (epoch.value != expected) {
            throw SessionFailure.Changed()
        }

        withContext(context = NonCancellable) {
            storageCall { storage.saveSession(session = session) }

            cachedSession = session

            if (newAccount){
                epoch.value = expected + 1
            }
        }
    }

    suspend fun clearLocal(storage: SecureAuthSessionStorage, expected: Long = generation.value)  = mutex.withLock {
        if (epoch.value != expected) {
            throw SessionFailure.Changed()
        }

        withContext(NonCancellable) {
            storageCall { storage.clearSession() }

            cachedSession = null

            epoch.value += 1
        }
    }

    private suspend fun <T> storageCall(block: suspend () -> T): T = try {
        block()
    } catch (error: CancellationException) {
        throw error
    } catch (error: Exception) {
        throw SessionFailure.Storage(error)
    }
}
