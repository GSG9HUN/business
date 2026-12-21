package com.dc.melodiasmario.platform

/** Represents the result of reading a native Keychain item. */
class KeychainReadResult(
    val value: String?,
    val status: Int
)

/** Provides native Keychain operations to the Kotlin application. */
interface IosKeychain {

    /** Reads the serialized authentication session. */
    fun read(): KeychainReadResult

    /** Stores the serialized authentication session. */
    fun write(value: String): Int

    /** Removes the serialized authentication session. */
    fun delete(): Int

    /**
     * Encrypts a serialized authentication session.
     */
    fun encrypt(plainText: String): String?

    /**
     * Decrypts a stored authentication payload.
     */
    fun decrypt(encryptedPayload: String): String?
}

private const val KEYCHAIN_SUCCESS = 0

internal fun IosKeychain.readSession(): String? {
    val result = read()

    check(value = result.status == KEYCHAIN_SUCCESS) {
        "Unable to read Keychain item: ${result.status}"
    }

    return result.value
}
