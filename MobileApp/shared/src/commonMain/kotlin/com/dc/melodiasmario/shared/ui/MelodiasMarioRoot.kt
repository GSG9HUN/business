package com.dc.melodiasmario.shared.ui

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.material3.Button
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.key
import androidx.compose.runtime.mutableStateListOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.dc.melodiasmario.core.common.navigation.AppRoute
import com.dc.melodiasmario.core.commonui.biometric.AppLockHost
import com.dc.melodiasmario.core.commonui.biometric.BiometricAuthenticator
import com.dc.melodiasmario.core.commonui.components.MLoadingScreen
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MText
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.Res
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioTheme
import com.dc.melodiasmario.core.commonui.designsystem.theme.toThemeMode
import com.dc.melodiasmario.core.commonui.feedback.FeedbackVibrator
import com.dc.melodiasmario.core.commonui.feedback.state.MToastHostState
import com.dc.melodiasmario.core.presentation.biometric.AppLockController
import com.dc.melodiasmario.shared.generated.resources.startup_refresh_failed
import com.dc.melodiasmario.shared.generated.resources.startup_retry
import com.dc.melodiasmario.shared.generated.resources.startup_settings_failed
import com.dc.melodiasmario.shared.generated.resources.startup_storage_failed
import com.dc.melodiasmario.shared.presentation.navigation.AppRouteBackStackSaver
import com.dc.melodiasmario.shared.presentation.navigation.replaceAll
import com.dc.melodiasmario.shared.presentation.startup.AppStartupPhase
import com.dc.melodiasmario.shared.presentation.startup.AppStartupViewModel
import org.jetbrains.compose.resources.stringResource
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
            StartupRetry(phase = startupState.phase, onRetry = appStartupViewModel::retry)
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

                if (startupState.phase == AppStartupPhase.Ready) {
                    MelodiasMarioApp(
                        backStack = backStack,
                        toastHostState = toastHostState,
                        hapticsEnabled = settings.hapticFeedbackEnabled,
                        isAppForeground = isAppForeground,
                        feedbackVibrator = feedbackVibrator
                    )
                } else {
                    MLoadingScreen()
                }
            }
        }
    }
}

@Composable
private fun StartupRetry(phase: AppStartupPhase, onRetry: () -> Unit) {
    val message = when (phase) {
        AppStartupPhase.SettingsError -> Res.string.startup_settings_failed
        AppStartupPhase.StorageError -> Res.string.startup_storage_failed
        else -> Res.string.startup_refresh_failed
    }

    Column(
        modifier = Modifier.fillMaxSize().padding(24.dp),
        horizontalAlignment = Alignment.CenterHorizontally,
        verticalArrangement = Arrangement.Center
    ) {
        MText(text = stringResource(message))
        Spacer(modifier = Modifier.height(16.dp))
        Button(onClick = onRetry) {
            MText(text = stringResource(Res.string.startup_retry))
        }
    }
}
