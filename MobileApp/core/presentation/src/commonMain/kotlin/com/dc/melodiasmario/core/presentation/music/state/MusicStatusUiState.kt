package com.dc.melodiasmario.core.presentation.music.state

import com.dc.melodiasmario.core.model.audioeffect.MusicSoundProfile

/**
 * Prepared confirmed preferences; nullable fields retain unavailable-data semantics.
 * @property guildName Confirmed guild name when server preferences are available.
 * @property soundProfile Recognized sound without inspecting settings from Compose.
 * @property voteSkip Confirmed skip-voting preference, or null when unavailable.
 * @property persistent Confirmed continuous-presence preference, or null when unavailable.
 * @property isDjRoleConfigured Whether a DJ role is configured, or null when server preferences are unavailable.
 * @property djRoleName Resolved role label; null for an unset, missing or unavailable role.
 */
data class MusicStatusUiState(
    val guildName: String? = null,
    val soundProfile: MusicSoundProfile = MusicSoundProfile.Unknown,
    val voteSkip: Boolean? = null,
    val persistent: Boolean? = null,
    val isDjRoleConfigured: Boolean? = null,
    val djRoleName: String? = null
)
