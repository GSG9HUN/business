package com.dc.melodiasmario.core.datastore.auth

/**
 * Stores encrypted authentication payloads in the iOS Keychain.
 */
actual class SessionStorage(
    private val cipher: AuthSessionCipher,
    private val readValue: () -> String?,
    private val writeValue: (value: String) -> Int,
    private val deleteValue: () -> Int
) {

    actual suspend fun read(): String? {
        val encryptedSession = readValue() ?: return null

        return cipher.decrypt(encryptedPayload = encryptedSession)
    }

    actual suspend fun write(value: String) {
        val encryptedSession = cipher.encrypt(plainText = value)

        val status = writeValue(encryptedSession)

        check(value = status == KEYCHAIN_SUCCESS) {
            "Unable to save Keychain item: $status"
        }
    }

    actual suspend fun clear() {
        val status = deleteValue()

        check(value = status == KEYCHAIN_SUCCESS) {
            "Unable to delete Keychain item: $status"
        }
    }

    private companion object {
        const val KEYCHAIN_SUCCESS = 0
    }
}
