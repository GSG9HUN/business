package com.dc.melodiasmario.feature.audioeffect.presentation.state

import com.dc.melodiasmario.core.model.audioeffect.AudioEffectsSettings
import com.dc.melodiasmario.core.model.audioeffect.AudioEffectsSnapshot
import com.dc.melodiasmario.core.model.audioeffect.MusicSoundProfile
import com.dc.melodiasmario.core.model.currenttrack.CurrentTrack
import com.dc.melodiasmario.core.presentation.command.CommandUiState
import com.dc.melodiasmario.core.presentation.music.state.MusicStatusUiState
import com.dc.melodiasmario.feature.audioeffect.presentation.model.AudioEffectsTab

/** Keeps editable settings separate from confirmed server state and command completion.
 * @property snapshot Last confirmed settings and guild preset metadata.
 * @property draft Local settings pending application.
 * @property selectedBand Index of the selected frequency across tab changes.
 * @property selectedProfile Recognized confirmed profile, with distinct Custom and Unknown states.
 * @property isLoading Whether the initial snapshot, manual refresh or preset page is being read.
 * @property isCommandInFlight Whether a mutation or playback command is awaiting completion.
 * @property synchronized Whether this editing session has observed the active player.
 * @property loadFailed Whether the latest foreground operation or snapshot read failed.
 * @property currentTrack Live shared playback snapshot for the mini player and output volume.
 * @property isConnected Whether the bot is connected to a voice channel.
 * @property tab Selected basic, advanced or preset destination.
 * @property showMusicStatus Whether the header music status panel is visible.
 * @property musicStatus Confirmed server and sound details for the info panel.
 * @property isMusicStatusLoading Whether read-only status details are being refreshed.
 */
data class AudioEffectsUiState(
    val snapshot: AudioEffectsSnapshot? = null,
    val draft: AudioEffectsSettings = AudioEffectsSettings(),
    val isLoading: Boolean = true,
    override val isCommandInFlight: Boolean = false,
    val synchronized: Boolean = false,
    val loadFailed: Boolean = false,
    val tab: AudioEffectsTab = AudioEffectsTab.Basic,
    val currentTrack: CurrentTrack? = null,
    val isConnected: Boolean = false,
    val showMusicStatus: Boolean = false,
    val musicStatus: MusicStatusUiState? = null,
    val isMusicStatusLoading: Boolean = false,
    val selectedBand: Int = 2,
    val selectedProfile: MusicSoundProfile = MusicSoundProfile.Unknown
) : CommandUiState<AudioEffectsUiState> {
    override fun withCommandInFlight(isCommandInFlight: Boolean): AudioEffectsUiState {
        return copy(isCommandInFlight = isCommandInFlight)
    }

    /** Whether edits can currently be submitted to the selected guild. */
    val canEdit: Boolean get() = synchronized && !isLoading && !isCommandInFlight

    /** Number of EQ bands awaiting an explicit apply. */
    val changedBandCount: Int
        get() {
            val confirmed = snapshot?.settings ?: return 0
            return draft.equalizer.indices.count { index -> draft.equalizer[index] != confirmed.equalizer[index] }
        }

    /** Whether applying would change the last confirmed sound configuration. */
    val dirty: Boolean get() = snapshot?.settings != null && draft != snapshot.settings
}
