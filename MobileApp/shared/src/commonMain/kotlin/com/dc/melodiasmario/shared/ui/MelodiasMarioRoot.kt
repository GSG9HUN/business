package com.dc.melodiasmario.shared.ui

import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.key
import androidx.compose.runtime.mutableStateListOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.dc.melodiasmario.core.common.navigation.AppRoute
import com.dc.melodiasmario.core.commonui.biometric.AppLockHost
import com.dc.melodiasmario.core.commonui.biometric.BiometricAuthenticator
import com.dc.melodiasmario.core.commonui.components.MLoadingScreen
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioTheme
import com.dc.melodiasmario.core.commonui.designsystem.theme.toThemeMode
import com.dc.melodiasmario.core.commonui.feedback.FeedbackVibrator
import com.dc.melodiasmario.core.commonui.feedback.state.MToastHostState
import com.dc.melodiasmario.core.presentation.biometric.AppLockController
import com.dc.melodiasmario.shared.presentation.navigation.AppRouteBackStackSaver
import com.dc.melodiasmario.shared.presentation.navigation.replaceAll
import com.dc.melodiasmario.shared.presentation.startup.AppStartupPhase
import com.dc.melodiasmario.shared.presentation.startup.AppStartupViewModel
import com.dc.melodiasmario.shared.ui.startup.StartupRetryScreen
import org.koin.compose.viewmodel.koinViewModel

/** Renders the shared application root and coordinates initial navigation. */
@Composable
fun MelodiasMarioRoot(
    toastHostState: MToastHostState,
    isAppForeground: () -> Boolean,
    feedbackVibrator: FeedbackVibrator,
    appLockController: AppLockController,
    biometricAuthenticator: BiometricAuthenticator,
    applyLocale: (languageCode: String) -> Unit,
    appStartupViewModel: AppStartupViewModel = koinViewModel()
) {
    val startupState by appStartupViewModel.uiState.collectAsStateWithLifecycle()

    val settings by appStartupViewModel.settings.collectAsStateWithLifecycle()

    val backStack = rememberSaveable(saver = AppRouteBackStackSaver) {
        mutableStateListOf(AppRoute.Login)
    }

    var appliedLanguageCode by remember { mutableStateOf<String?>(value = null) }

    if (startupState.phase == AppStartupPhase.LoadingSettings) {
        MLoadingScreen()
        return
    }

    if (startupState.phase == AppStartupPhase.SettingsError) {
        MelodiasMarioTheme(themeMode = settings.theme.toThemeMode()) {
            StartupRetryScreen(phase = startupState.phase, onRetry = appStartupViewModel::retry)
        }
        return
    }

    LaunchedEffect(key1 = settings.languageCode) {
        applyLocale(settings.languageCode)
        appliedLanguageCode = settings.languageCode
    }

    if (appliedLanguageCode != settings.languageCode) {
        MLoadingScreen()
        return
    }

    LaunchedEffect(key1 = startupState.phase) {
        when (startupState.phase) {
            AppStartupPhase.Login -> {
                backStack.replaceAll(route = AppRoute.Login)
                appStartupViewModel.onInitialNavigationApplied()
            }

            AppStartupPhase.GuildSelector -> {
                backStack.replaceAll(route = AppRoute.GuildSelector)
                appStartupViewModel.onInitialNavigationApplied()
            }

            else -> Unit
        }
    }

    key(appliedLanguageCode) {
        MelodiasMarioTheme(themeMode = settings.theme.toThemeMode()) {
            AppLockHost(
                appLockController = appLockController,
                biometricAuthenticator = biometricAuthenticator,
                onSignedOut = appStartupViewModel::onSignedOut
            ) {
                LaunchedEffect(key1 = startupState.phase) {
                    if (startupState.phase == AppStartupPhase.AwaitingUnlock) {
                        appStartupViewModel.onUnlocked()
                    }
                }

                when (startupState.phase) {
                    AppStartupPhase.Ready -> {
                        MelodiasMarioApp(
                            backStack = backStack,
                            toastHostState = toastHostState,
                            hapticsEnabled = settings.hapticFeedbackEnabled,
                            isAppForeground = isAppForeground,
                            feedbackVibrator = feedbackVibrator
                        )
                    }

                    AppStartupPhase.RefreshError,
                    AppStartupPhase.StorageError -> {
                        StartupRetryScreen(
                            phase = startupState.phase,
                            onRetry = appStartupViewModel::retry
                        )
                    }

                    else -> MLoadingScreen()
                }
            }
        }
    }
}
