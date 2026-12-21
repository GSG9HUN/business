package com.dc.melodiasmario.di

import com.dc.melodiasmario.core.commonui.biometric.BiometricAuthenticator
import com.dc.melodiasmario.core.commonui.feedback.FeedbackVibrator
import com.dc.melodiasmario.core.commonui.feedback.model.MToastData
import com.dc.melodiasmario.core.commonui.feedback.model.MToastType
import com.dc.melodiasmario.core.commonui.feedback.state.MToastHostState
import com.dc.melodiasmario.core.commonui.playbacknotification.PlaybackNotificationController
import com.dc.melodiasmario.core.data.auth.AuthSessionMemoryCache
import com.dc.melodiasmario.core.datastore.auth.SecureAuthSessionStorageImpl
import com.dc.melodiasmario.core.datastore.biometric.BiometricSettingsStorage
import com.dc.melodiasmario.core.datastore.locale.AppLocaleController
import com.dc.melodiasmario.core.domain.auth.SecureAuthSessionStorage
import com.dc.melodiasmario.core.presentation.biometric.AppLockController
import com.dc.melodiasmario.feature.queue.presentation.playlist.QueuePlaylistSaveFeedback
import com.dc.melodiasmario.feature.queue.presentation.playlist.QueuePlaylistSaveResult
import com.dc.melodiasmario.platform.IosKeychain
import org.koin.core.module.Module
import org.koin.dsl.module
import com.dc.melodiasmario.core.datastore.auth.SessionStorage
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.IO
import com.dc.melodiasmario.core.datastore.auth.AuthSessionCipher
import com.dc.melodiasmario.platform.readSession

internal fun iosModule(keychain: IosKeychain): Module = module {
    single { MToastHostState() }
    single { FeedbackVibrator() }
    single { BiometricSettingsStorage() }
    single { BiometricAuthenticator() }
    single { AppLocaleController() }
    single { PlaybackNotificationController() }

    single {
        AuthSessionCipher(
            encryptValue = keychain::encrypt,
            decryptValue = keychain::decrypt
        )
    }

    single {
        SessionStorage(
            cipher = get(),
            readValue = keychain::readSession,
            writeValue = keychain::write,
            deleteValue = keychain::delete
        )
    }

    single<SecureAuthSessionStorage> {
        SecureAuthSessionStorageImpl(
            sessionStorage = get(),
            ioDispatcher = Dispatchers.IO
        )
    }

    single<QueuePlaylistSaveFeedback> {
        val toastHostState = get<MToastHostState>()

        object : QueuePlaylistSaveFeedback {
            override suspend fun show(result: QueuePlaylistSaveResult) {
                toastHostState.showToast(
                    toast = MToastData(
                        message = result.errorDetail ?: result.playlistName,
                        type = result.succeeded.takeIf { it }?.let {
                            MToastType.Success
                        } ?: MToastType.Error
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
            clearLocalSession = { authSessionMemoryCache.clearLocal(storage = secureAuthSessionStorage) }
        )
    }
}
