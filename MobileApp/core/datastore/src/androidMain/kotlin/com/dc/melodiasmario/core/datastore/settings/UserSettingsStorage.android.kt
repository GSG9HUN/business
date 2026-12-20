package com.dc.melodiasmario.core.datastore.settings

import android.content.Context
import com.dc.melodiasmario.core.model.settings.UserSettings
import org.koin.core.annotation.Single

/**
 * Provides user settings storage for the settings layer.
 */
@Single
actual class UserSettingsStorage(private val context: Context) {
    private val sharedPreferences =
        context.getSharedPreferences("user_settings", Context.MODE_PRIVATE)

    /**
     * Reads the current user settings.
     */
    actual suspend fun getSettings(): UserSettings? {

        if (!sharedPreferences.contains(UserSettingsKeys.THEME)) {
            return null
        }

        val theme = sharedPreferences.getString(UserSettingsKeys.THEME, UserSettings.Default.theme)
            ?: UserSettings.Default.theme

        val languageCode =
            sharedPreferences.getString(UserSettingsKeys.LANGUAGE_CODE, UserSettings.Default.languageCode)
                ?: UserSettings.Default.languageCode

        val hapticFeedbackEnabled = sharedPreferences.getBoolean(
            UserSettingsKeys.HAPTIC_FEEDBACK_ENABLED,
            UserSettings.Default.hapticFeedbackEnabled
        )

        val soundEffectsEnabled = sharedPreferences.getBoolean(
            UserSettingsKeys.SOUND_EFFECTS_ENABLED,
            UserSettings.Default.soundEffectsEnabled
        )
        val telemetryEnabled = sharedPreferences.getBoolean(
            UserSettingsKeys.TELEMETRY_ENABLED,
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
        sharedPreferences.edit()
            .putString(UserSettingsKeys.THEME, settings.theme)
            .putString(UserSettingsKeys.LANGUAGE_CODE, settings.languageCode)
            .putBoolean(UserSettingsKeys.HAPTIC_FEEDBACK_ENABLED, settings.hapticFeedbackEnabled)
            .putBoolean(UserSettingsKeys.SOUND_EFFECTS_ENABLED, settings.soundEffectsEnabled)
            .putBoolean(UserSettingsKeys.TELEMETRY_ENABLED, settings.telemetryEnabled)
            .apply()
    }

    /**
     * Clears the state and resources owned by UserSettingsStorage.
     */
    actual suspend fun clear() {
        val editor = sharedPreferences.edit()

        UserSettingsKeys.SETTINGS_KEYS.forEach { settingKey -> editor.remove(settingKey) }

        editor.apply()
    }
}
