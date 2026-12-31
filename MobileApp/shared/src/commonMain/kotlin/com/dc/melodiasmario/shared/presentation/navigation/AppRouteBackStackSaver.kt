package com.dc.melodiasmario.shared.presentation.navigation

import androidx.compose.runtime.mutableStateListOf
import androidx.compose.runtime.saveable.Saver
import androidx.compose.runtime.snapshots.SnapshotStateList
import com.dc.melodiasmario.core.common.navigation.AppRoute
import kotlinx.serialization.json.Json

private val routeJson = Json { ignoreUnknownKeys = true }

/**
 * Saves and restores the application navigation stack.
 */
val AppRouteBackStackSaver: Saver<SnapshotStateList<AppRoute>, List<*>> = Saver(
    save = { backStack ->
        backStack.map { route ->
            routeJson.encodeToString(
                serializer = AppRoute.serializer(),
                value = route
            )
        }
    },
    restore = { saved ->
        val routes = saved
            .filterIsInstance<String>()
            .mapNotNull(::restoreRoute)
            .ifEmpty { listOf(AppRoute.Login) }

        mutableStateListOf<AppRoute>().apply {
            addAll(elements = routes)
        }
    }
)

/**
 * Restores a single navigation destination.
 */
private fun restoreRoute(value: String): AppRoute? {
    return try {
        routeJson.decodeFromString(
            deserializer = AppRoute.serializer(),
            string = value
        )
    } catch (_: IllegalArgumentException) {
        null
    }
}
