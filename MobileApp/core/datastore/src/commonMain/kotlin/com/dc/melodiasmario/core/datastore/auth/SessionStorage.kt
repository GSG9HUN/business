package com.dc.melodiasmario.core.datastore.auth

/**
 * Provides platform-specific secure storage for serialized
 * authentication sessions.
 */
expect class SessionStorage {

    /**
     * Reads the stored authentication payload.
     */
    suspend fun read(): String?

    /**
     * Persists the supplied authentication payload.
     */
    suspend fun write(value: String)

    /**
     * Removes the stored authentication payload.
     */
    suspend fun clear()
}
