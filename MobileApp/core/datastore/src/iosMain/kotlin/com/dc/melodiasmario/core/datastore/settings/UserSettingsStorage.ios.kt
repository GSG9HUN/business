package com.dc.melodiasmario.core.datastore.settings

import com.dc.melodiasmario.core.model.settings.UserSettings
import platform.Foundation.NSUserDefaults

/**
 * Provides user settings storage for the settings layer.
 */
actual class UserSettingsStorage {
    /**
     * Reads the current user settings.
     */
    private val sharedPreferences = NSUserDefaults.standardUserDefaults

    actual suspend fun getSettings(): UserSettings? {
        if (!sharedPreferences.contains(KEY_THEME)) {
            return null
        }

        val theme = sharedPreferences.stringForKey(KEY_THEME, UserSettings.Default.theme)
            ?: UserSettings.Default.theme

        val languageCode =
            sharedPreferences.stringForKey(KEY_LANGUAGE_CODE, UserSettings.Default.languageCode)
                ?: UserSettings.Default.languageCode

        val hapticFeedbackEnabled = sharedPreferences.boolForKey(
            KEY_HAPTIC_FEEDBACK_ENABLED,
            UserSettings.Default.hapticFeedbackEnabled
        )

        val soundEffectsEnabled = sharedPreferences.boolForKey(
            KEY_SOUND_EFFECTS_ENABLED,
            UserSettings.Default.soundEffectsEnabled
        )
        val telemetryEnabled = sharedPreferences.boolForKey(
            KEY_TELEMETRY_ENABLED,
            UserSettings.Default.telemetryEnabled
        )

        return UserSettings(
            theme = theme,
            languageCode = languageCode,
            hapticFeedbackEnabled = hapticFeedbackEnabled,
            soundEffectsEnabled = soundEffectsEnabled,
            telemetryEnabled = telemetryEnabled
        )
    }

    /**
     * Persists the supplied user settings.
     */
    actual suspend fun saveSettings(settings: UserSettings) {
        sharedPreferences.setObject(settings.languageCode, forKey = KEY_LANGUAGE_CODE)
        sharedPreferences.setObject(settings.theme, forKey = KEY_THEME)
        sharedPreferences.setBool(settings.hapticFeedbackEnabled, forKey = KEY_HAPTIC_FEEDBACK_ENABLED)
        sharedPreferences.setBool(settings.soundEffectsEnabled, forKey = KEY_SOUND_EFFECTS_ENABLED)
        sharedPreferences.setBool(settings.telemetryEnabled, forKey = KEY_TELEMETRY_ENABLED)
    }

    /**
     * Clears the state and resources owned by UserSettingsStorage.
     */
    actual suspend fun clear() {
        SETTINGS_KEYS.forEach { settingsKey ->
            sharedPreferences.removeObjectForKey(settingsKey)
        }
    }
    private companion object {
        private const val KEY_THEME = "theme"
        private const val KEY_LANGUAGE_CODE = "language_code"
        private const val KEY_HAPTIC_FEEDBACK_ENABLED = "haptic_feedback_enabled"
        private const val KEY_SOUND_EFFECTS_ENABLED = "sound_effects_enabled"
        private const val KEY_TELEMETRY_ENABLED = "telemetry_enabled"

        val SETTINGS_KEYS = listOf(
            KEY_LANGUAGE_CODE,
            KEY_THEME,
            KEY_HAPTIC_FEEDBACK_ENABLED,
            KEY_SOUND_EFFECTS_ENABLED,
            KEY_TELEMETRY_ENABLED
        )
    }
}
