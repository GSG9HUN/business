package com.dc.melodiasmario.core.datastore.auth

/**
 * Delegates AES-GCM encryption to the native iOS implementation.
 */
actual open class AuthSessionCipher(
    private val encryptValue: (plainText: String) -> String?,
    private val decryptValue: (encryptedPayload: String) -> String?
) {

    actual open fun encrypt(plainText: String): String {
        return checkNotNull(value = encryptValue(plainText)) {
            "Unable to encrypt authentication session."
        }
    }

    actual open fun decrypt(encryptedPayload: String): String {
        return checkNotNull(value = decryptValue(encryptedPayload)) {
            "Unable to decrypt authentication session."
        }
    }
}
