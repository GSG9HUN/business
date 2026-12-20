package com.dc.melodiasmario.feature.playlisttrack.presentation

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.dc.melodiasmario.core.common.Resource
import com.dc.melodiasmario.core.commonui.music.validation.canSubmitMusicInput
import com.dc.melodiasmario.core.domain.botcontrol.usecase.ObserveBotCommandStatusUseCase
import com.dc.melodiasmario.core.domain.playlisttrack.usecase.AddPlaylistTrackUseCase
import com.dc.melodiasmario.core.domain.playlisttrack.usecase.GetPlaylistDetailUseCase
import com.dc.melodiasmario.core.domain.playlisttrack.usecase.LoadPlaylistUseCase
import com.dc.melodiasmario.core.domain.playlisttrack.usecase.RemovePlaylistTrackUseCase
import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveGuildRealtimeUseCase
import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveRealtimeConnectionStateUseCase
import com.dc.melodiasmario.core.domain.search.usecase.GetMusicSearchCapabilitiesUseCase
import com.dc.melodiasmario.core.domain.search.usecase.SearchMusicUseCase
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEventNames
import com.dc.melodiasmario.core.model.realtime.PlaylistRealtimeEvent
import com.dc.melodiasmario.core.presentation.command.BotCommandCoordinator
import com.dc.melodiasmario.core.presentation.command.CommandLock
import com.dc.melodiasmario.core.presentation.job.PresentationJobHandler
import com.dc.melodiasmario.core.presentation.music.search.MusicSearchController
import com.dc.melodiasmario.core.presentation.realtime.RealtimeRefreshObserver
import com.dc.melodiasmario.core.presentation.runAction
import com.dc.melodiasmario.core.presentation.runBotCommand
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharedFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asSharedFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.filter
import kotlinx.coroutines.flow.filterIsInstance
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.flow.map
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch
import org.koin.core.annotation.KoinViewModel

/**
 * Coordinates playlist track events, observable UI state, and one-time effects.
 */
@KoinViewModel
class PlaylistTrackViewModel(
    private val getPlaylistDetailUseCase: GetPlaylistDetailUseCase,
    private val removePlaylistTrackUseCase: RemovePlaylistTrackUseCase,
    private val addPlaylistTrackUseCase: AddPlaylistTrackUseCase,
    private val loadPlaylistUseCase: LoadPlaylistUseCase,
    private val getMusicSearchCapabilitiesUseCase: GetMusicSearchCapabilitiesUseCase,
    private val searchMusicUseCase: SearchMusicUseCase,
    private val observeGuildRealtimeUseCase: ObserveGuildRealtimeUseCase,
    private val observeBotCommandStatusUseCase: ObserveBotCommandStatusUseCase,
    private val observeRealtimeConnectionStateUseCase: ObserveRealtimeConnectionStateUseCase
) : ViewModel() {
    private val _uiState = MutableStateFlow(value = PlaylistTrackUiState())

    /**
     * Read-only presentation state observed by UI consumers.
     */
    val uiState: StateFlow<PlaylistTrackUiState> = _uiState.asStateFlow()

    private val events = MutableSharedFlow<PlaylistTrackEvent>(extraBufferCapacity = 64)
    private val _effect = MutableSharedFlow<PlaylistTrackEffect>()

    /**
     * One-time presentation outcomes observed by UI consumers.
     */
    val effect: SharedFlow<PlaylistTrackEffect> = _effect.asSharedFlow()

    private var currentGuildId: String? = null
    private var currentPlaylistId: String? = null
    private val presentationJobHandler = PresentationJobHandler<JobKey>(coroutineScope = viewModelScope)
    private val commandLock = CommandLock(uiState = _uiState)

    private val botCommandCoordinator = BotCommandCoordinator(
        coroutineScope = viewModelScope,
        observeGuildRealtime = observeGuildRealtimeUseCase::invoke,
        observeCommandStatus = observeBotCommandStatusUseCase::invoke
    )

    private val musicSearchController = MusicSearchController(
        getCapabilities = getMusicSearchCapabilitiesUseCase::invoke,
        searchMusic = searchMusicUseCase::invoke,
        uiState = _uiState,
        effects = _effect,
        failureEffect = PlaylistTrackEffect.Message.SearchFailed,
        coroutineScope = viewModelScope,
        currentGuildIdProvider = { currentGuildId }
    )
    private val isScreenVisible = MutableStateFlow(value = false)

    private val realtimeRefreshObserver = RealtimeRefreshObserver(
        connectionState = observeRealtimeConnectionStateUseCase(),
        refreshIntervalMillis = FALLBACK_INTERVAL_MILLIS
    )

    init {
        collectEvents()
    }

    /** Updates whether screen-specific synchronization is allowed. */
    fun setScreenVisible(visible: Boolean) {
        isScreenVisible.value = visible
    }

    /**
     * Submits a user or lifecycle event to the feature event-processing flow.
     */
    fun onEvent(event: PlaylistTrackEvent) {
        viewModelScope.launch {
            events.emit(value = event)
        }
    }

    private suspend fun dispatchEvent(event: PlaylistTrackEvent) {
        when {
            event.isCommandEvent() -> {
                if (!startCommandIfIdle()) {
                    return
                }
                presentationJobHandler.launchLatest(key = JobKey.Command) {
                    try {
                        handleCommandEvent(event = event)
                    } finally {
                        finishCommand()
                    }
                }
            }

            else -> handleEvent(event = event)
        }
    }

    private fun collectEvents() {
        viewModelScope.launch {
            events.collect { event ->
                dispatchEvent(event = event)
            }
        }
    }

    private suspend fun handleEvent(event: PlaylistTrackEvent) {

        if (_uiState.value.isCommandInFlight
            && event !is PlaylistTrackEvent.Load
            && event != PlaylistTrackEvent.BackClicked
        ) {
            return
        }

        when (event) {
            is PlaylistTrackEvent.Load -> loadPlaylist(guildId = event.guildId, playlistId = event.playlistId)
            PlaylistTrackEvent.BackClicked -> _effect.emit(value = PlaylistTrackEffect.Navigation.Back)
            PlaylistTrackEvent.Refresh -> refreshClicked()
            PlaylistTrackEvent.MoreClicked -> moreClicked()
            PlaylistTrackEvent.DismissDialog -> closeDialog()
            PlaylistTrackEvent.AddMusicClicked -> addMusicClicked()
            is PlaylistTrackEvent.TrackMoreClicked -> trackMoreClicked(orderNumber = event.orderNumber)
            is PlaylistTrackEvent.RemoveClicked -> removeClicked(orderNumber = event.orderNumber)
            is PlaylistTrackEvent.ModeChanged -> musicSearchController.updateMode(mode = event.mode)
            is PlaylistTrackEvent.ManualDraftChanged -> updateManualDraft(value = event.value)
            is PlaylistTrackEvent.SearchQueryChanged -> musicSearchController.onQueryChanged(query = event.value)
            is PlaylistTrackEvent.ProviderChanged -> musicSearchController.onProviderChanged(providerId = event.id)
            is PlaylistTrackEvent.KindChanged -> musicSearchController.onKindChanged(kind = event.kind)
            is PlaylistTrackEvent.ResultClicked -> musicSearchController.selectResult(resultId = event.id)
            PlaylistTrackEvent.SearchSubmitted -> musicSearchController.submit()
            PlaylistTrackEvent.NextPage -> musicSearchController.loadNextPage()
            PlaylistTrackEvent.RetrySearch -> musicSearchController.retry()
            PlaylistTrackEvent.RetryCapabilities -> musicSearchController.loadCapabilities()
            // Ordering actions stay disabled until the backend supports them.
            is PlaylistTrackEvent.Move, PlaylistTrackEvent.Shuffle -> Unit
            is PlaylistTrackEvent.RemoveConfirmed,
            PlaylistTrackEvent.LoadPlaylist,
            PlaylistTrackEvent.ManualAdd,
            PlaylistTrackEvent.AddSelectedResult -> Unit // Dispatched by the serialized command branch.
        }
    }

    private fun loadPlaylist(guildId: String, playlistId: String) {

        if (currentGuildId == guildId && currentPlaylistId == playlistId && _uiState.value.playlist != null) {
            return
        }

        presentationJobHandler.cancel(key = JobKey.Page)

        clearCommandExecution()
        musicSearchController.clear()

        currentGuildId = guildId
        currentPlaylistId = playlistId

        botCommandCoordinator.start(guildId = guildId)

        _uiState.value = PlaylistTrackUiState()

        observePlaylistChanges(guildId = guildId, playlistId = playlistId)

        observeConnection(guildId = guildId, playlistId = playlistId)

        refreshPlaylist()
    }

    private fun refreshClicked() {

        if (_uiState.value.canModify || _uiState.value.hasLoadError) {
            refreshPlaylist()
        }
    }

    private fun refreshPlaylist() {
        val playlistId = currentPlaylistId ?: return
        presentationJobHandler.cancel(key = JobKey.Page)
        presentationJobHandler.launchLatest(key = JobKey.Page) {
            fetchPlaylist(playlistId = playlistId)
        }
    }

    private suspend fun fetchPlaylist(playlistId: String) {
        getPlaylistDetailUseCase(playlistId = playlistId)
            .map { result ->
                presentationJobHandler.ensureCurrent()

                result.takeUnless { response ->
                    response is Resource.Success && response.data.guildId != currentGuildId
                }
                    ?: Resource.Error(error = IllegalStateException("Playlist belongs to a different guild"))
            }
            .runAction(
                uiState = _uiState,
                effects = _effect,
                failureEffect = PlaylistTrackEffect.Message.OperationFailed,
                onLoading = { currentUiState ->
                    currentUiState.copy(
                        isLoading = currentUiState.playlist == null,
                        isRefreshing = currentUiState.playlist != null,
                        hasLoadError = false
                    )
                },
                onSuccessWithData = { state, playlist ->
                    state.copy(playlist = playlist, isLoading = false, isRefreshing = false, hasLoadError = false)
                },
                onError = { state, _ ->
                    state.copy(isLoading = false, isRefreshing = false, hasLoadError = true)
                }
            )
    }

    private fun moreClicked() {

        if (_uiState.value.playlist != null) {
            openDialog(dialog = PlaylistTrackDialog.More)
        }
    }

    private suspend fun addMusicClicked() {

        if (!_uiState.value.canModify) {
            return
        }

        openDialog(dialog = PlaylistTrackDialog.AddMusic)
        musicSearchController.loadCapabilities()
    }

    private fun trackMoreClicked(orderNumber: Int) {

        if (_uiState.value.canModify) {
            openDialog(dialog = PlaylistTrackDialog.TrackActions(orderNumber = orderNumber))
        }
    }

    private fun removeClicked(orderNumber: Int) {

        if (_uiState.value.canModify) {
            openDialog(dialog = PlaylistTrackDialog.ConfirmRemove(orderNumber = orderNumber))
        }
    }

    private fun updateManualDraft(value: String) {
        _uiState.update { currentUiState ->
            currentUiState.copy(
                addMusic = currentUiState.addMusic.copy(
                    manualDraft = value,
                    canSubmitManual = value.canSubmitMusicInput()
                )
            )
        }
    }

    private suspend fun handleCommandEvent(event: PlaylistTrackEvent) {
        val playlistId = currentPlaylistId ?: return
        when (event) {
            is PlaylistTrackEvent.RemoveConfirmed -> removeTrack(playlistId = playlistId, orderNumber = event.orderNumber)
            PlaylistTrackEvent.LoadPlaylist -> loadIntoQueue(playlistId = playlistId)
            PlaylistTrackEvent.ManualAdd -> addManualTrack(playlistId = playlistId)
            PlaylistTrackEvent.AddSelectedResult -> addSelectedTrack(playlistId = playlistId)
            else -> Unit
        }
    }

    private suspend fun removeTrack(playlistId: String, orderNumber: Int) {
        val track = _uiState.value.tracks.firstOrNull { track -> track.orderNumber == orderNumber } ?: return
        removePlaylistTrackUseCase(playlistId = playlistId, trackNumber = track.orderNumber)
            .runAction(
                uiState = _uiState,
                effects = _effect,
                successEffect = PlaylistTrackEffect.Message.TrackRemoved,
                failureEffect = PlaylistTrackEffect.Message.OperationFailed,
                afterSuccess = { closeDialog() }
            )
        fetchPlaylist(playlistId = playlistId)
    }

    private suspend fun loadIntoQueue(playlistId: String) {

        if (_uiState.value.tracks.isEmpty()) {
            return
        }

        loadPlaylistUseCase(playlistId = playlistId)
            .runBotCommand(
                uiState = _uiState,
                effects = _effect,
                acceptedEffect = PlaylistTrackEffect.Message.CommandAccepted,
                failureEffect = PlaylistTrackEffect.Message.OperationFailed,
                afterAccepted = { command ->
                    botCommandCoordinator.handleCompletion(
                        command = command,
                        onSucceeded = {
                            closeDialog()
                            _effect.emit(value = PlaylistTrackEffect.Message.PlaylistLoaded)
                        },
                        onFailed = { _effect.emit(value = PlaylistTrackEffect.Message.OperationFailed) },
                        onTimedOut = { _effect.emit(value = PlaylistTrackEffect.Message.CommandTimedOut) }
                    )
                }
            )
        fetchPlaylist(playlistId = playlistId)
    }

    private suspend fun addManualTrack(playlistId: String) {
        val query = _uiState.value.addMusic.manualDraft.trim()

        if (!query.canSubmitMusicInput()) {
            return
        }

        addPlaylistTrackUseCase(playlistId = playlistId, query = query)
            .runBotCommand(
                uiState = _uiState,
                effects = _effect,
                acceptedEffect = PlaylistTrackEffect.Message.CommandAccepted,
                failureEffect = PlaylistTrackEffect.Message.OperationFailed,
                afterAccepted = { command ->
                    botCommandCoordinator.handleCompletion(
                        command = command,
                        onSucceeded = {
                            closeDialog()
                            _effect.emit(value = PlaylistTrackEffect.Message.TrackAdded)
                        },
                        onFailed = { _effect.emit(value = PlaylistTrackEffect.Message.OperationFailed) },
                        onTimedOut = { _effect.emit(value = PlaylistTrackEffect.Message.CommandTimedOut) }
                    )
                }
            )
        fetchPlaylist(playlistId = playlistId)
    }

    private suspend fun addSelectedTrack(playlistId: String) {
        val music = _uiState.value.addMusic

        val result = music.results.firstOrNull { searchResult -> searchResult.id == music.selectedResultId }
            ?: return

        val url = result.canonicalUrl
            ?.takeIf { textValue -> result.canEnqueue && textValue.isNotBlank() }
            ?: return

        addPlaylistTrackUseCase(playlistId = playlistId, query = url)
            .runBotCommand(
                uiState = _uiState,
                effects = _effect,
                acceptedEffect = PlaylistTrackEffect.Message.CommandAccepted,
                failureEffect = PlaylistTrackEffect.Message.OperationFailed,
                afterAccepted = { command ->
                    botCommandCoordinator.handleCompletion(
                        command = command,
                        onSucceeded = {
                            closeDialog()
                            _effect.emit(value = PlaylistTrackEffect.Message.TrackAdded)
                        },
                        onFailed = { _effect.emit(value = PlaylistTrackEffect.Message.OperationFailed) },
                        onTimedOut = { _effect.emit(value = PlaylistTrackEffect.Message.CommandTimedOut) }
                    )
                }
            )
        fetchPlaylist(playlistId = playlistId)
    }

    private fun openDialog(dialog: PlaylistTrackDialog) {
        _uiState.update { currentUiState -> currentUiState.copy(dialog = dialog) }
    }

    private fun closeDialog() {
        musicSearchController.clear()
        _uiState.update { currentUiState -> currentUiState.copy(dialog = PlaylistTrackDialog.None) }
    }

    private fun startCommandIfIdle(): Boolean {

        if (currentPlaylistId == null
            || !_uiState.value.canModify
            || !commandLock.startIfIdle()
        ) {
            return false
        }

        presentationJobHandler.cancel(key = JobKey.Page)
        musicSearchController.cancel()
        return true
    }

    private suspend fun finishCommand() {

        if (presentationJobHandler.isCurrent()) {
            commandLock.finish()
        }
    }

    private fun clearCommandExecution() {
        presentationJobHandler.cancel(key = JobKey.Command)
        commandLock.finish()
    }

    override fun onCleared() {
        presentationJobHandler.cancelAll()
        botCommandCoordinator.clear()
        presentationJobHandler.cancel(key = JobKey.Page)
        clearCommandExecution()
        musicSearchController.cancel()
        presentationJobHandler.cancel(key = JobKey.Realtime)
        super.onCleared()
    }

    private fun observePlaylistChanges(
        guildId: String,
        playlistId: String
    ) {
        presentationJobHandler.launchLatest(key = JobKey.Realtime) {
            observeGuildRealtimeUseCase(guildId = guildId)
                .filterIsInstance<PlaylistRealtimeEvent>()
                .filter { playlistEvent ->
                    playlistEvent.playlistId == playlistId ||
                        (playlistEvent.eventName == MobileRealtimeEventNames.PlaylistUpdated && playlistEvent.playlistId == ALL_PLAYLISTS)
                }
                .collect { playlistEvent ->
                    if (!isScreenVisible.value) {
                        return@collect
                    }

                    presentationJobHandler.ensureCurrent()

                    when (playlistEvent.eventName) {
                        MobileRealtimeEventNames.PlaylistDeleted -> {
                            presentationJobHandler.cancel(key = JobKey.Page)

                            _effect.emit(
                                value = PlaylistTrackEffect.Navigation.Back
                            )
                        }

                        MobileRealtimeEventNames.PlaylistUpdated,
                        MobileRealtimeEventNames.PlaylistTracksChanged -> {
                            refreshPlaylist()
                        }
                    }
                }
        }
    }

    private fun observeConnection(
        guildId: String,
        playlistId: String
    ) {
        presentationJobHandler.launchLatest(key = JobKey.Connection) {
            realtimeRefreshObserver.observeWhileVisible(isVisible = isScreenVisible) {
                _uiState.first { playlistState -> !playlistState.isLoading && !playlistState.isRefreshing && !playlistState.isCommandInFlight }

                if (currentGuildId == guildId && currentPlaylistId == playlistId) {
                    refreshPlaylist()
                }
            }
        }
    }

    private enum class JobKey {
        Command,
        Page,
        Realtime,
        Connection
    }

    private companion object {
        const val ALL_PLAYLISTS = "*"
        const val FALLBACK_INTERVAL_MILLIS = 15_000L
    }
}
