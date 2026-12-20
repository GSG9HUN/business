package com.dc.melodiasmario

import androidx.compose.ui.window.ComposeUIViewController
import com.dc.melodiasmario.core.common.AppConstants
import com.dc.melodiasmario.core.commonui.biometric.BiometricAuthenticator
import com.dc.melodiasmario.core.commonui.feedback.FeedbackVibrator
import com.dc.melodiasmario.core.commonui.feedback.model.MToastData
import com.dc.melodiasmario.core.commonui.feedback.model.MToastType
import com.dc.melodiasmario.core.commonui.feedback.state.MToastHostState
import com.dc.melodiasmario.core.commonui.playbacknotification.PlaybackNotificationController
import com.dc.melodiasmario.core.data.auth.AuthSessionMemoryCache
import com.dc.melodiasmario.core.datastore.biometric.BiometricSettingsStorage
import com.dc.melodiasmario.core.datastore.locale.AppLocaleController
import com.dc.melodiasmario.core.domain.auth.SecureAuthSessionStorage
import com.dc.melodiasmario.core.domain.auth.usecase.AuthDeepLinkDispatcher
import com.dc.melodiasmario.core.presentation.biometric.AppLockController
import com.dc.melodiasmario.feature.queue.presentation.playlist.QueuePlaylistSaveFeedback
import com.dc.melodiasmario.feature.queue.presentation.playlist.QueuePlaylistSaveResult
import com.dc.melodiasmario.shared.di.SharedModule
import com.dc.melodiasmario.shared.di.module
import org.koin.core.context.startKoin
import org.koin.dsl.module
import platform.UIKit.UIApplication
import platform.UIKit.UIApplicationState
import platform.UIKit.UIViewController

private val iosModule = module {
    single { MToastHostState() }
    single { FeedbackVibrator() }
    single { BiometricSettingsStorage() }
    single { BiometricAuthenticator() }
    single { AppLocaleController() }
    single { PlaybackNotificationController() }

    single<QueuePlaylistSaveFeedback> {
        val toastHostState = get<MToastHostState>()

        object : QueuePlaylistSaveFeedback {
            override suspend fun show(result: QueuePlaylistSaveResult) {
                toastHostState.showToast(
                    toast = MToastData(
                        message = result.errorDetail
                            ?: result.playlistName,
                        type = if (result.succeeded) {
                            MToastType.Success
                        } else {
                            MToastType.Error
                        }
                    )
                )
            }
        }
    }

    single {
        val biometricSettingsStorage = get<BiometricSettingsStorage>()
        val secureAuthSessionStorage = get<SecureAuthSessionStorage>()
        val authSessionMemoryCache = get<AuthSessionMemoryCache>()

        AppLockController(
            hasStoredSession = { secureAuthSessionStorage.getSession() != null },
            loadEnabled = { biometricSettingsStorage.isEnabled() },
            saveEnabled = { enabled -> biometricSettingsStorage.setEnabled(enabled = enabled) },
            clearLocalSession = {
                secureAuthSessionStorage.clearSession()
                authSessionMemoryCache.clear()
            }
        )
    }
}

private val iosKoin by lazy {
    startKoin {
        properties(
            values = mapOf(
                AppConstants.Properties.API_BASE_URL to
                    AppConstants.URLs.BASE_URL
            )
        )

        modules(
            SharedModule().module(),
            iosModule
        )
    }.koin
}

/** Creates the shared application host for SwiftUI. */
fun MainViewController(): UIViewController {
    val koin = iosKoin

    return ComposeUIViewController {
        MelodiasMarioRoot(
            userSettingsStore = koin.get(),
            userSettingsStorage = koin.get(),
            appLocaleController = koin.get(),
            refreshSessionUseCase = koin.get(),
            toastHostState = koin.get(),
            isAppForeground = {
                UIApplication.sharedApplication.applicationState ==
                    UIApplicationState.UIApplicationStateActive
            },
            feedbackVibrator = koin.get(),
            appLockController = koin.get(),
            biometricAuthenticator = koin.get()
        )
    }
}

/** Forwards the OAuth exchange ticket received by SwiftUI. */
fun handleAuthTicket(ticket: String) {
    if (ticket.isNotBlank()) {
        iosKoin.get<AuthDeepLinkDispatcher>().dispatchTicket(ticket = ticket)
    }
}
