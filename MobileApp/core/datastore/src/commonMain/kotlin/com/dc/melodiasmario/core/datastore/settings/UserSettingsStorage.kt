package com.dc.melodiasmario.core.datastore.settings

import com.dc.melodiasmario.core.model.settings.UserSettings

/**
 * Provides user settings storage for the settings layer.
 */
expect class UserSettingsStorage {
    /**
     * Reads the current user settings.
     */
    suspend fun getSettings(): UserSettings?

    /**
     * Persists the supplied user settings.
     */
    suspend fun saveSettings(settings: UserSettings)

    /**
     * Clears the state and resources owned by UserSettingsStorage.
     */
    suspend fun clear()
}

/** Defines storage keys shared by all platform implementations. */
internal object UserSettingsKeys {

    const val THEME = "theme"
    const val LANGUAGE_CODE = "language_code"
    const val HAPTIC_FEEDBACK_ENABLED = "haptic_feedback_enabled"
    const val SOUND_EFFECTS_ENABLED = "sound_effects_enabled"
    const val TELEMETRY_ENABLED = "telemetry_enabled"

    val SETTINGS_KEYS = listOf(
        THEME,
        LANGUAGE_CODE,
        HAPTIC_FEEDBACK_ENABLED,
        SOUND_EFFECTS_ENABLED,
        TELEMETRY_ENABLED
    )
}
