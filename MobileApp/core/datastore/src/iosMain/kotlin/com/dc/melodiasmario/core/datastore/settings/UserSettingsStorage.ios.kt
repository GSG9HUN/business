package com.dc.melodiasmario.core.datastore.settings

import com.dc.melodiasmario.core.datastore.settings.UserSettingsKeys.SETTINGS_KEYS
import com.dc.melodiasmario.core.model.settings.UserSettings
import org.koin.core.annotation.Single
import platform.Foundation.NSUserDefaults

/**
 * Provides user settings storage for the settings layer.
 */
@Single
actual class UserSettingsStorage {
    /**
     * Reads the current user settings.
     */
    private val sharedPreferences = NSUserDefaults.standardUserDefaults

    actual suspend fun getSettings(): UserSettings? {
        if (sharedPreferences.objectForKey(UserSettingsKeys.THEME) == null) {
            return null
        }


        val theme = sharedPreferences.stringForKey(UserSettingsKeys.THEME) ?: UserSettings.Default.theme

        val languageCode = sharedPreferences.stringForKey(UserSettingsKeys.LANGUAGE_CODE)
                ?: UserSettings.Default.languageCode

        val hapticFeedbackEnabled = sharedPreferences.boolForKey(UserSettingsKeys.HAPTIC_FEEDBACK_ENABLED)

        val soundEffectsEnabled = sharedPreferences.boolForKey(UserSettingsKeys.SOUND_EFFECTS_ENABLED)

        val telemetryEnabled = sharedPreferences.boolForKey(UserSettingsKeys.TELEMETRY_ENABLED)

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
        sharedPreferences.setObject(settings.languageCode, forKey = UserSettingsKeys.LANGUAGE_CODE)
        sharedPreferences.setObject(settings.theme, forKey = UserSettingsKeys.THEME)
        sharedPreferences.setBool(settings.hapticFeedbackEnabled, forKey = UserSettingsKeys.HAPTIC_FEEDBACK_ENABLED)
        sharedPreferences.setBool(settings.soundEffectsEnabled, forKey = UserSettingsKeys.SOUND_EFFECTS_ENABLED)
        sharedPreferences.setBool(settings.telemetryEnabled, forKey = UserSettingsKeys.TELEMETRY_ENABLED)
    }

    /**
     * Clears the state and resources owned by UserSettingsStorage.
     */
    actual suspend fun clear() {
        SETTINGS_KEYS.forEach { settingsKey ->
            sharedPreferences.removeObjectForKey(settingsKey)
        }
    }
}
