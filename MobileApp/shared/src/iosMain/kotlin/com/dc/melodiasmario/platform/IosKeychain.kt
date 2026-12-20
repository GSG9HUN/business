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
}
