package com.dc.melodiasmario.core.common

/**
 * Groups app constants values used by the application.
 */
object AppConstants {

    /**
     * Groups urls values used by app constants.
     */
    object URLs{
        /**
         * Base url exposed by urls.
         */
        const val BASE_URL: String = "https://api.melodiasmario.hu/api"

    }

    /**
     * Groups properties values used by app constants.
     */
    object Properties{
        /**
         * Api base url exposed by properties.
         */
        const val API_BASE_URL: String = "api_base_url"
    }

    /**
     * Polling interval ms exposed by app constants.
     */
    const val POLLING_INTERVAL_MS: Long = 2000L
}
