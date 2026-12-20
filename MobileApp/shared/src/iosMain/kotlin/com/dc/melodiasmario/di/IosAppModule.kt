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

private const val KEYCHAIN_SUCCESS = 0
internal fun iosModule(keychain: IosKeychain): Module = module {
    single { MToastHostState() }
    single { FeedbackVibrator() }
    single { BiometricSettingsStorage() }
    single { BiometricAuthenticator() }
    single { AppLocaleController() }
    single { PlaybackNotificationController() }

    single<SecureAuthSessionStorage> {
        SecureAuthSessionStorageImpl(
            storage = keychain.createSessionStorage(),
            ioDispatcher = Dispatchers.IO
        )
    }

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


private fun IosKeychain.createSessionStorage(): SessionStorage {
    return SessionStorage(
        readValue = {
            val result = read()

            check(value = result.status == KEYCHAIN_SUCCESS) {
                "Unable to read Keychain item: ${result.status}"
            }

            result.value
        },
        writeValue = { value ->
            val status = write(value = value)

            check(value = status == KEYCHAIN_SUCCESS) { "Unable to save Keychain item: $status" }
        },
        deleteValue = {
            val status = delete()

            check(value = status == KEYCHAIN_SUCCESS) {
                "Unable to delete Keychain item: $status"
            }
        }
    )
}
