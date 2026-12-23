package com.dc.melodiasmario.core.datastore.auth

import android.content.Context
import androidx.datastore.core.DataStore
import androidx.datastore.preferences.core.Preferences
import androidx.datastore.preferences.core.edit
import androidx.datastore.preferences.core.stringPreferencesKey
import androidx.datastore.preferences.preferencesDataStore
import kotlinx.coroutines.flow.first

private val Context.authSessionDataStore by preferencesDataStore(name = "secure_auth_session")

/**
 * Stores encrypted authentication payloads in Android DataStore.
 */
actual class SessionStorage internal constructor(
    private val cipher: AuthSessionCipher,
    private val dataStore: DataStore<Preferences>
) {

    constructor(context: Context) : this(
        cipher = AuthSessionCipher(),
        dataStore = context.applicationContext.authSessionDataStore
    )

    actual suspend fun read(): String? {
        val encryptedSession = dataStore.data
            .first()[KEY_SESSION]
            ?: return null

        return cipher.decrypt(encryptedPayload = encryptedSession)
    }

    actual suspend fun write(value: String) {
        val encryptedSession = cipher.encrypt(plainText = value)

        dataStore.edit { preferences ->
            preferences[KEY_SESSION] = encryptedSession
        }
    }

    actual suspend fun clear() {
        dataStore.edit { preferences -> preferences.remove(KEY_SESSION) }
    }

    private companion object {
        val KEY_SESSION = stringPreferencesKey(name = "session")
    }
}
