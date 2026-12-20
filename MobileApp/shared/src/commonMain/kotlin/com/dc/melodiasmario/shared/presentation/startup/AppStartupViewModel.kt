package com.dc.melodiasmario.shared.presentation.startup

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.dc.melodiasmario.core.common.Resource
import com.dc.melodiasmario.core.domain.auth.SessionFailure
import com.dc.melodiasmario.core.domain.auth.usecase.RefreshSessionUseCase
import com.dc.melodiasmario.core.domain.profile.usecase.ObserveUserSettingsUseCase
import com.dc.melodiasmario.core.domain.profile.usecase.RestoreUserSettingsUseCase
import com.dc.melodiasmario.core.model.settings.UserSettings
import com.dc.melodiasmario.core.presentation.job.PresentationJobHandler
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import org.koin.core.annotation.KoinViewModel

/** Coordinates preference restoration and authenticated application startup. */
@KoinViewModel
class AppStartupViewModel(
    private val observeUserSettingsUseCase: ObserveUserSettingsUseCase,
    private val restoreUserSettingsUseCase: RestoreUserSettingsUseCase,
    private val refreshSessionUseCase: RefreshSessionUseCase
) : ViewModel() {

    private val _uiState = MutableStateFlow(value = AppStartupUiState())

    /** Exposes the current startup phase. */
    val uiState: StateFlow<AppStartupUiState> = _uiState.asStateFlow()

    /** Exposes preferences used by the shared application root. */
    val settings: StateFlow<UserSettings> = observeUserSettingsUseCase()

    private val presentationJobHandler = PresentationJobHandler<JobKey>(coroutineScope = viewModelScope)

    init {
        restoreSettings()
    }

    private fun restoreSettings() {
        presentationJobHandler.launchIfIdle(key = JobKey.Settings) {
            restoreUserSettingsUseCase()
                .collect { result ->
                    presentationJobHandler.ensureCurrent()

                    when (result) {
                        Resource.Loading -> Unit

                        is Resource.Success -> {
                            _uiState.update { state -> state.copy(phase = AppStartupPhase.AwaitingUnlock) }
                        }

                        is Resource.Error -> {
                            _uiState.update { state -> state.copy(phase = AppStartupPhase.AwaitingUnlock) }
                        }
                    }
                }
        }
    }

    /** Restores authentication after the application lock permits access. */
    fun onUnlocked() {
        if (_uiState.value.phase != AppStartupPhase.AwaitingUnlock) {
            return
        }

        _uiState.update { state -> state.copy(phase = AppStartupPhase.RestoringSession) }

        presentationJobHandler.launchIfIdle(key = JobKey.Session) {
            refreshSessionUseCase()
                .collect { result ->
                    presentationJobHandler.ensureCurrent()

                    when (result) {
                        Resource.Loading -> Unit

                        is Resource.Success -> {
                            _uiState.update { state -> state.copy(phase = AppStartupPhase.GuildSelector) }
                        }

                        is Resource.Error -> {
                            _uiState.update { state -> state.copy(phase = startupFailurePhase(result.error)) }
                        }
                    }
                }
        }
    }

    /** Retries the failed step without bypassing the application lock. */
    fun retry() {
        when (_uiState.value.phase) {
            AppStartupPhase.SettingsError -> {
                _uiState.value = AppStartupUiState()
                restoreSettings()
            }
            AppStartupPhase.RefreshError, AppStartupPhase.StorageError ->
                _uiState.update { it.copy(phase = AppStartupPhase.AwaitingUnlock) }
            else -> Unit
        }
    }

    /** Marks the initial navigation decision as applied. */
    fun onInitialNavigationApplied() {
        _uiState.update { state -> state.copy(phase = AppStartupPhase.Ready) }
    }

    /** Cancels authentication restoration after local sign-out. */
    fun onSignedOut() {
        presentationJobHandler.cancel(key = JobKey.Session)

        _uiState.update { state -> state.copy(phase = AppStartupPhase.Login) }
    }

    override fun onCleared() {
        presentationJobHandler.cancelAll()
        super.onCleared()
    }

    private enum class JobKey {
        Settings,
        Session
    }
}

internal fun startupFailurePhase(error: Throwable): AppStartupPhase = when (error) {
    is SessionFailure.Missing, is SessionFailure.Rejected -> AppStartupPhase.Login
    is SessionFailure.Storage -> AppStartupPhase.StorageError
    else -> AppStartupPhase.RefreshError
}
