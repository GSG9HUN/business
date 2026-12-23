package com.dc.melodiasmario.core.datastore.locale

import platform.Foundation.NSUserDefaults

/** Applies the selected application language on iOS. */
actual class AppLocaleController {

    private val preferences = NSUserDefaults.standardUserDefaults

    /** Updates the application language used by Compose resources. */
    actual fun applyLocale(languageCode: String) {
        val selectedLanguage = languageCode.lowercase()
            .takeIf { language -> language in SUPPORTED_LANGUAGES } ?: DEFAULT_LANGUAGE

        preferences.setObject(arrayListOf(selectedLanguage), forKey = LANGUAGE_KEY)
    }

    private companion object {
        const val LANGUAGE_KEY = "AppleLanguages"
        const val DEFAULT_LANGUAGE = "en"

        val SUPPORTED_LANGUAGES = setOf("hu", "en")
    }
}
