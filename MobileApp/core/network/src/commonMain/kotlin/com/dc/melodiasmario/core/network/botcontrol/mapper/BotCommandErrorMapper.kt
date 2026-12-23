package com.dc.melodiasmario.core.network.botcontrol.mapper

import kotlinx.serialization.SerializationException
import kotlinx.serialization.json.Json
import kotlinx.serialization.json.JsonObject
import kotlinx.serialization.json.JsonPrimitive
import kotlinx.serialization.json.contentOrNull

/** Extracts the backend error code from a command result. */
internal fun String?.toErrorKey(): String? {
    if (isNullOrBlank()) {
        return null
    }

    return try {
        val result = Json.parseToJsonElement(string = this) as? JsonObject
        val errorCode = result?.get(key = "errorCode") as? JsonPrimitive

        errorCode?.contentOrNull
            ?.takeIf { value -> value.isNotBlank() }
    } catch (_: SerializationException) {
        null
    }
}
