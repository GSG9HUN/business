package com.dc.melodiasmario.shared.presentation.startup

/** Describes the current application startup phase. */
enum class AppStartupPhase {
    LoadingSettings,
    AwaitingUnlock,
    RestoringSession,
    SettingsError,
    StorageError,
    RefreshError,
    Login,
    GuildSelector,
    Ready
}

/** Represents application-wide startup state. */
data class AppStartupUiState(val phase: AppStartupPhase = AppStartupPhase.LoadingSettings)
