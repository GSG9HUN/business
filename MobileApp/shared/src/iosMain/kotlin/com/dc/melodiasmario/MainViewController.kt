package com.dc.melodiasmario

import androidx.compose.runtime.remember
import androidx.compose.ui.window.ComposeUIViewController
import com.dc.melodiasmario.core.common.AppConstants
import com.dc.melodiasmario.core.common.navigation.AppRoute
import com.dc.melodiasmario.core.common.navigation.guildIdOrNull
import com.dc.melodiasmario.core.commonui.playbacknotification.PlaybackNotificationController
import com.dc.melodiasmario.core.datastore.locale.AppLocaleController
import com.dc.melodiasmario.core.domain.auth.usecase.AuthDeepLinkDispatcher
import com.dc.melodiasmario.core.domain.playbackmonitor.usecase.ObserveCurrentPlaybackMonitorUseCase
import com.dc.melodiasmario.core.presentation.biometric.AppLockController
import com.dc.melodiasmario.di.iosModule
import com.dc.melodiasmario.platform.IosKeychain
import com.dc.melodiasmario.shared.di.SharedModule
import com.dc.melodiasmario.shared.di.module
import com.dc.melodiasmario.shared.ui.MelodiasMarioRoot
import org.koin.core.Koin
import org.koin.core.context.startKoin
import platform.UIKit.UIApplication
import platform.UIKit.UIApplicationState
import platform.UIKit.UIViewController

private lateinit var iosKoin: Koin

/** Initializes dependencies provided by the native iOS application. */
fun initializeIos(keychain: IosKeychain, playbackDisplay: String = "") {
    if (::iosKoin.isInitialized) {
        return
    }

    iosKoin = startKoin {
        properties(
            values = mapOf(
                AppConstants.Properties.API_BASE_URL to AppConstants.URLs.BASE_URL
            )
        )

        modules(
            SharedModule().module(),
            iosModule(
                keychain = keychain,
                playbackDisplay = playbackDisplay
            )
        )
    }.koin
}

/** Creates the native host for the shared Compose application. */
fun MainViewController(): UIViewController {
    val koin = iosKoin

    val localeController = koin.get<AppLocaleController>()
    val playbackController =
        koin.get<PlaybackNotificationController>()
    val appLockController = koin.get<AppLockController>()
    //val playbackDisplay = koin.get<IosPlaybackDisplay>()

    return ComposeUIViewController {
        val observePlayback = remember {
            koin.get<ObserveCurrentPlaybackMonitorUseCase>()
        }

        /*BindIosPlayback(
            controller = playbackController,
            observePlayback = observePlayback,
            appLockController = appLockController,
            display = playbackDisplay
        )*/

        MelodiasMarioRoot(
            toastHostState = koin.get(),
            feedbackVibrator = koin.get(),
            appLockController = appLockController,
            biometricAuthenticator = koin.get(),
            applyLocale = localeController::applyLocale,
            isAppForeground = {
                UIApplication.sharedApplication.applicationState == UIApplicationState.UIApplicationStateActive
            },
            onRouteChanged = { route ->
                val guildId = route.guildIdOrNull()

                /*if (route == AppRoute.Login || route == AppRoute.GuildSelector || (guildId != null && playbackController.guildId.value != guildId)) {
                    playbackController.stop()
                }*/
            }
        )
    }
}

/** Forwards authentication tickets received by SwiftUI. */
fun handleAuthTicket(ticket: String) {
    ticket.takeIf { value -> value.isNotBlank() }
        ?.let { authTicket ->
            iosKoin.get<AuthDeepLinkDispatcher>()
                .dispatchTicket(ticket = authTicket)
        }
}
