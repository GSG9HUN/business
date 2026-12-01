package com.dc.melodiasmario.core.presentation.music.mapper

import com.dc.melodiasmario.core.model.audioeffect.mapper.recognizeSoundProfile
import com.dc.melodiasmario.core.model.musicstatus.MusicStatus
import com.dc.melodiasmario.core.presentation.music.state.MusicStatusUiState

/** Prepares profile identity and role data from a complete confirmed status. */
fun MusicStatus.toMusicStatusUiState(): MusicStatusUiState = MusicStatusUiState(
    guildName = serverSettings.guildName,
    soundProfile = audioSettings.recognizeSoundProfile(),
    voteSkip = serverSettings.voteSkip,
    persistent = serverSettings.persistent,
    isDjRoleConfigured = serverSettings.djRoleId != null,
    djRoleName = serverSettings.roles.firstOrNull { role -> role.id == serverSettings.djRoleId }?.name
)
