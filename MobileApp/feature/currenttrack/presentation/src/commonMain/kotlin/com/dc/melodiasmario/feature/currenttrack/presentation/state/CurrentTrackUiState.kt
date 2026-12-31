package com.dc.melodiasmario.feature.currenttrack.presentation.state

import com.dc.melodiasmario.core.model.currenttrack.Track
import com.dc.melodiasmario.core.presentation.music.search.MusicSearchUiState
import com.dc.melodiasmario.core.presentation.music.state.MAddMusicSheetState
import com.dc.melodiasmario.core.presentation.music.state.MusicStatusUiState
import com.dc.melodiasmario.core.presentation.queue.TrackQueueUiState
import com.dc.melodiasmario.feature.currenttrack.presentation.dialog.CurrentTrackDialog

/**
 * Defines current track presentation state shared with UI consumers.
 *
 * @property isLoading Is loading.
 * @property errorMessage Error message.
 * @property header Header.
 * @property playback Playback.
 * @property queue Queue.
 * @property actions Actions.
 * @property addMusic Add music.
 * @property dialog Dialog.
 * @property favorite Confirmed personal favorite state for the displayed source.
 * @property showMusicStatus Whether the header music status panel is visible.
 * @property musicStatus Confirmed server and sound details for the info panel.
 * @property isMusicStatusLoading Whether read-only status details are being refreshed.
 */
data class CurrentTrackUiState(
    val isLoading: Boolean = false,
    val errorMessage: String? = null,
    val header: CurrentTrackHeaderUiState = CurrentTrackHeaderUiState(),
    val playback: CurrentTrackPlaybackUiState = CurrentTrackPlaybackUiState(),
    val queue: CurrentTrackQueueUiState = CurrentTrackQueueUiState(),
    val actions: CurrentTrackActionsUiState = CurrentTrackActionsUiState(),
    override val addMusic: MAddMusicSheetState = MAddMusicSheetState(),
    val dialog: CurrentTrackDialog? = null,
    val favorite: CurrentTrackFavoriteUiState = CurrentTrackFavoriteUiState(),
    val showMusicStatus: Boolean = false,
    val musicStatus: MusicStatusUiState? = null,
    val isMusicStatusLoading: Boolean = false
) : MusicSearchUiState<CurrentTrackUiState>, TrackQueueUiState<Track, CurrentTrackUiState> {

    /**
     * Resolves the player content from the latest playback and voice state.
     */
    val nowPlayingState: NowPlayingState
        get() = when {
            playback.currentTrack?.currentTrack != null -> NowPlayingState.Active

            isLoading -> NowPlayingState.Loading

            header.guildBotStatus == null -> NowPlayingState.Unknown

            header.guildBotStatus.isConnectedToVoice -> NowPlayingState.Idle

            else -> NowPlayingState.Disconnected
        }

    override val isCommandInFlight: Boolean
        get() = actions.isCommandInFlight

    override val tracks: List<Track>
        get() = queue.tracks

    override fun withCommandInFlight(isCommandInFlight: Boolean): CurrentTrackUiState {
        return copy(
            actions = actions.copy(
                isCommandInFlight = isCommandInFlight,
                isJoining = isCommandInFlight && actions.isJoining
            ),
            addMusic = addMusic.copy(commandInFlight = isCommandInFlight)
        )
    }

    override fun withTracks(tracks: List<Track>): CurrentTrackUiState {
        return copy(queue = queue.copy(tracks = tracks))
    }

    override fun withAddMusic(addMusic: MAddMusicSheetState): CurrentTrackUiState {
        return copy(addMusic = addMusic)
    }
}
