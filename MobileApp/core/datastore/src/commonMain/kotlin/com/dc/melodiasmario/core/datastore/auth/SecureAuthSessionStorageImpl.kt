package com.dc.melodiasmario.core.datastore.auth

import com.dc.melodiasmario.core.domain.auth.SecureAuthSessionStorage
import com.dc.melodiasmario.core.model.auth.AuthSession
import kotlinx.coroutines.CoroutineDispatcher
import kotlinx.coroutines.sync.Mutex
import kotlinx.coroutines.sync.withLock
import kotlinx.coroutines.withContext
import kotlinx.serialization.json.Json

/**
 * Coordinates secure authentication session persistence
 * across supported platforms.
 */
class SecureAuthSessionStorageImpl(
    private val sessionStorage: SessionStorage,
    private val ioDispatcher: CoroutineDispatcher
) : SecureAuthSessionStorage {

    private val mutex = Mutex()

    private val json = Json { ignoreUnknownKeys = true }

    override suspend fun saveSession(
        session: AuthSession
    ) {
        access {
            val serializedSession = json.encodeToString(
                serializer = AuthSession.serializer(),
                value = session
            )

            sessionStorage.write(value = serializedSession)
        }
    }

    override suspend fun getSession(): AuthSession? {
        return access {
            val serializedSession = sessionStorage.read()
                ?: return@access null

            json.decodeFromString(
                deserializer = AuthSession.serializer(),
                string = serializedSession
            )
        }
    }

    override suspend fun clearSession() {
        access { sessionStorage.clear() }
    }

    private suspend fun <T> access(block: suspend () -> T): T {
        return mutex.withLock {
            withContext(context = ioDispatcher) { block() }
        }
    }
}
