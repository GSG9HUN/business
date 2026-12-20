package com.dc.melodiasmario

import androidx.compose.ui.window.ComposeUIViewController
import com.dc.melodiasmario.core.common.AppConstants
import com.dc.melodiasmario.core.domain.auth.usecase.AuthDeepLinkDispatcher
import com.dc.melodiasmario.di.iosModule
import com.dc.melodiasmario.shared.di.SharedModule
import com.dc.melodiasmario.shared.di.module
import com.dc.melodiasmario.shared.ui.MelodiasMarioRoot
import org.koin.core.context.startKoin
import platform.UIKit.UIApplication
import platform.UIKit.UIApplicationState
import platform.UIKit.UIViewController

private val iosKoin by lazy {
    startKoin {
        properties(values = mapOf(AppConstants.Properties.API_BASE_URL to AppConstants.URLs.BASE_URL))
        modules(SharedModule().module(), iosModule)
    }.koin
}

/** Creates the iOS host for the shared Compose application. */
fun MainViewController(): UIViewController {
    val koin = iosKoin

    return ComposeUIViewController {
        MelodiasMarioRoot(
            userSettingsStore = koin.get(),
            userSettingsStorage = koin.get(),
            appLocaleController = koin.get(),
            refreshSessionUseCase = koin.get(),
            toastHostState = koin.get(),
            feedbackVibrator = koin.get(),
            appLockController = koin.get(),
            biometricAuthenticator = koin.get(),
            isAppForeground = { UIApplication.sharedApplication.applicationState == UIApplicationState.UIApplicationStateActive }
        )
    }
}

/** Forwards authentication tickets received by the iOS application. */
fun handleAuthTicket(ticket: String) {
    ticket.takeIf { value -> value.isNotBlank() }
        ?.let { authTicket ->
            iosKoin.get<AuthDeepLinkDispatcher>().dispatchTicket(ticket = authTicket)
        }
}
