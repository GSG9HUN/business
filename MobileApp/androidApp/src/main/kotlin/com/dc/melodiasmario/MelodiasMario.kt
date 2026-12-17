package com.dc.melodiasmario

import android.app.Application
import com.dc.melodiasmario.core.common.AppConstants
import com.dc.melodiasmario.di.androidAppModule
import com.dc.melodiasmario.shared.di.SharedModule
import com.dc.melodiasmario.shared.di.module
import org.koin.android.ext.koin.androidContext
import org.koin.core.context.startKoin

/**
 * Provides melodias mario for the melodiasmario layer.
 */
class MelodiasMario : Application() {
    override fun onCreate() {
        super.onCreate()

        startKoin {
            androidContext(this@MelodiasMario)

            properties(
                values = mapOf(
                    AppConstants.Properties.API_BASE_URL to AppConstants.URLs.BASE_URL
                )
            )

            modules(
                SharedModule()
                    .module(),
                androidAppModule
            )
        }
    }
}
