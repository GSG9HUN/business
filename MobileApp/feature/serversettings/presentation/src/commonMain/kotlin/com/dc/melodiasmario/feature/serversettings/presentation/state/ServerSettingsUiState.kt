package com.dc.melodiasmario.feature.serversettings.presentation.state

import com.dc.melodiasmario.core.model.currenttrack.CurrentTrack
import com.dc.melodiasmario.core.model.serversettings.ServerSettings
import com.dc.melodiasmario.core.presentation.command.CommandUiState
import com.dc.melodiasmario.core.presentation.music.state.MusicStatusUiState

/**
 * Confirmed preferences, read state, foreground lock and local dialog visibility.
 * @property currentTrack Playback metadata for the selected guild.
 * @property isConnected Whether the playback monitor is connected for that guild.
 * @property isPlaybackLive Whether a successful playback update is available on the current connection.
 * @property settings Last confirmed preferences, or null before the first successful read.
 * @property isLoading Whether a settings snapshot is being read.
 * @property hasError Whether the last read failed and requires a retry.
 * @property isCommandInFlight Whether a foreground mutation owns the command lock.
 * @property showRolePicker Whether role selection was requested.
 * @property showStatus Whether the read-only music status dialog is open.
 * @property musicStatus Confirmed server and sound details for the info panel.
 * @property isMusicStatusLoading Whether read-only status details are being refreshed.
 */
data class ServerSettingsUiState(
    val settings: ServerSettings? = null,
    val isLoading: Boolean = true,
    val hasError: Boolean = false,
    override val isCommandInFlight: Boolean = false,
    val showRolePicker: Boolean = false,
    val showStatus: Boolean = false,
    val musicStatus: MusicStatusUiState? = null,
    val isMusicStatusLoading: Boolean = false,
    val currentTrack: CurrentTrack? = null,
    val isConnected: Boolean = false,
    val isPlaybackLive: Boolean = false
) : CommandUiState<ServerSettingsUiState> {

    /** Whether the last confirmed permissions and current request state allow a new change. */
    val canEdit: Boolean
        get() = settings?.canManage == true && !isLoading && !hasError && !isCommandInFlight

    /** Display name of the assigned role, or null if cleared or absent from the latest role list. */
    val djRoleName: String?
        get() = settings?.roles?.firstOrNull { role -> role.id == settings.djRoleId }?.name

    override fun withCommandInFlight(isCommandInFlight: Boolean): ServerSettingsUiState {
        return copy(isCommandInFlight = isCommandInFlight)
    }
}
