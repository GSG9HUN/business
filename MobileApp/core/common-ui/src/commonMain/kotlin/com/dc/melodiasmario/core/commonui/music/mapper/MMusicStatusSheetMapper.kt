package com.dc.melodiasmario.core.commonui.music.mapper

import androidx.compose.runtime.Composable
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.Res
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_active
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_bot
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_connected
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_disabled
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_disconnected
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_dj_role
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_empty_channel
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_enabled
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_idle
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_leave_disabled
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_leave_managed
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_load_failed
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_none
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_paused
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_persistent
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_playback
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_queue
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_sound
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_unknown
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_voice
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_volume
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_votes
import com.dc.melodiasmario.core.commonui.music.model.MMusicStatusDetail
import com.dc.melodiasmario.core.commonui.music.state.MMusicStatusSheetState
import com.dc.melodiasmario.core.model.currenttrack.CurrentTrack
import com.dc.melodiasmario.core.presentation.music.state.MusicStatusUiState
import org.jetbrains.compose.resources.stringResource

/**
 * Formats a complete status directly into localized label/value models without owning requests or mutations.
 * Missing status yields an error unless a read is in progress; neither state exposes partial playback facts.
 * @param extraDetails Prepared feature-specific facts appended only when the complete status is available.
 */
@Composable
fun musicStatusSheetState(
    currentTrack: CurrentTrack?,
    isConnected: Boolean,
    extraDetails: List<MMusicStatusDetail> = emptyList(),
    isRefreshing: Boolean = false,
    guildName: String? = null,
    musicStatus: MusicStatusUiState? = null,
    isLoading: Boolean = false
): MMusicStatusSheetState {
    val displayedGuildName = currentTrack?.guildName?.takeIf { name -> name.isNotBlank() }
        ?: guildName ?: musicStatus?.guildName.orEmpty()

    if (isLoading || musicStatus == null) {
        return MMusicStatusSheetState(
            guildName = displayedGuildName,
            isConnected = isConnected,
            details = emptyList(),
            isRefreshing = isRefreshing || isLoading,
            isLoading = isLoading,
            errorMessage = stringResource(resource = Res.string.music_status_load_failed).takeUnless { isLoading }
        )
    }

    val unknown = stringResource(resource = Res.string.music_status_unknown)
    val enabled = stringResource(resource = Res.string.music_status_enabled)
    val disabled = stringResource(resource = Res.string.music_status_disabled)
    val soundName = musicSoundProfileLabel(profile = musicStatus.soundProfile)
    val roleName = when (musicStatus.isDjRoleConfigured) {
        null -> unknown
        false -> stringResource(resource = Res.string.music_status_none)
        true -> musicStatus.djRoleName ?: unknown
    }
    val details = listOf(
        MMusicStatusDetail(
            label = stringResource(resource = Res.string.music_status_playback),
            value = stringResource(
                resource = when {
                    currentTrack?.isPlaying == true -> Res.string.music_status_active
                    currentTrack?.isPaused == true -> Res.string.music_status_paused
                    else -> Res.string.music_status_idle
                }
            )
        ),
        MMusicStatusDetail(
            label = stringResource(resource = Res.string.music_status_voice),
            value = currentTrack?.guildBotStatus?.connectedVoiceChannelName ?: unknown
        ),
        MMusicStatusDetail(
            label = stringResource(resource = Res.string.music_status_bot),
            value = stringResource(
                resource = if (currentTrack?.guildBotStatus?.connectedVoiceChannelName != null) {
                    Res.string.music_status_connected
                } else {
                    Res.string.music_status_disconnected
                }
            )
        ),
        MMusicStatusDetail(
            label = stringResource(resource = Res.string.music_status_volume),
            value = currentTrack?.volumePercent?.let { volume -> "$volume%" } ?: unknown
        ),
        MMusicStatusDetail(
            label = stringResource(resource = Res.string.music_status_sound),
            value = soundName
        ),
        MMusicStatusDetail(
            label = stringResource(resource = Res.string.music_status_queue),
            value = currentTrack?.queueTrackCount?.toString() ?: unknown
        ),
        MMusicStatusDetail(
            label = stringResource(resource = Res.string.music_status_votes),
            value = musicStatus.voteSkip?.let { voteSkip -> if (voteSkip) enabled else disabled } ?: unknown
        ),
        MMusicStatusDetail(
            label = stringResource(resource = Res.string.music_status_dj_role),
            value = roleName
        ),
        MMusicStatusDetail(
            label = stringResource(resource = Res.string.music_status_persistent),
            value = musicStatus.persistent?.let { persistent -> if (persistent) enabled else disabled } ?: unknown
        ),
        MMusicStatusDetail(
            label = stringResource(resource = Res.string.music_status_empty_channel),
            value = when (musicStatus.persistent) {
                true -> stringResource(resource = Res.string.music_status_leave_disabled)
                false -> stringResource(resource = Res.string.music_status_leave_managed)
                null -> unknown
            }
        )
    ) + extraDetails

    return MMusicStatusSheetState(
        guildName = displayedGuildName,
        isConnected = isConnected,
        details = details,
        isRefreshing = isRefreshing
    )
}
