package com.dc.melodiasmario.core.datastore.auth

import com.dc.melodiasmario.core.domain.auth.SecureAuthSessionStorage
import com.dc.melodiasmario.core.model.auth.AuthSession
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.IO
import kotlinx.coroutines.sync.Mutex
import kotlinx.coroutines.sync.withLock
import kotlinx.coroutines.withContext
import kotlinx.serialization.encodeToString
import kotlinx.serialization.json.Json

/** Persists authentication sessions through native Keychain operations. */
class SecureAuthSessionStorageImpl(
    private val readValue: () -> String?,
    private val writeValue: (value: String) -> Unit,
    private val deleteValue: () -> Unit
) : SecureAuthSessionStorage {

    private val mutex = Mutex()

    private val json = Json { ignoreUnknownKeys = true }

    override suspend fun saveSession(session: AuthSession) {
        withContext(context = Dispatchers.IO) {
            mutex.withLock {
                val serializedSession = json.encodeToString(value = session)

                writeValue(serializedSession)
            }
        }
    }

    override suspend fun getSession(): AuthSession? {
        return withContext(context = Dispatchers.IO) {
            mutex.withLock {
                readValue()?.let { serializedSession ->
                    json.decodeFromString<AuthSession>(string = serializedSession)
                }
            }
        }
    }

    override suspend fun clearSession() {
        withContext(context = Dispatchers.IO) {
            mutex.withLock { deleteValue() }
        }
    }
}
