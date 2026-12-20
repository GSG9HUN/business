package com.dc.melodiasmario.core.datastore.auth

/**
 * Delegates authentication payload persistence
 * to the native iOS Keychain.
 */
actual class SessionStorage(
    private val readValue: () -> String?,
    private val writeValue: (value: String) -> Unit,
    private val deleteValue: () -> Unit
) {

    actual suspend fun read(): String? { return readValue() }

    actual suspend fun write(value: String) { writeValue(value) }

    actual suspend fun clear() { deleteValue() }
}
