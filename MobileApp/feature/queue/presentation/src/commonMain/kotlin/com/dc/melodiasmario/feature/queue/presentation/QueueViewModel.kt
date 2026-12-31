package com.dc.melodiasmario.feature.queue.presentation

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.dc.melodiasmario.core.common.Resource
import com.dc.melodiasmario.core.commonui.music.validation.canSubmitMusicInput
import com.dc.melodiasmario.core.domain.botcontrol.usecase.ObserveBotCommandStatusUseCase
import com.dc.melodiasmario.core.domain.currentuser.usecase.GetCurrentUserUseCase
import com.dc.melodiasmario.core.domain.playbackmonitor.usecase.ObserveCurrentPlaybackMonitorUseCase
import com.dc.melodiasmario.core.domain.playbackmonitor.usecase.RefreshCurrentPlaybackMonitorUseCase
import com.dc.melodiasmario.core.domain.playbackmonitor.usecase.StartCurrentPlaybackMonitorUseCase
import com.dc.melodiasmario.core.domain.queue.usecase.AddToQueueUseCase
import com.dc.melodiasmario.core.domain.queue.usecase.ClearQueueUseCase
import com.dc.melodiasmario.core.domain.queue.usecase.MoveTrackToIndexUseCase
import com.dc.melodiasmario.core.domain.queue.usecase.RemoveFromQueueUseCase
import com.dc.melodiasmario.core.domain.queue.usecase.ShuffleQueueUseCase
import com.dc.melodiasmario.core.domain.search.usecase.GetMusicSearchCapabilitiesUseCase
import com.dc.melodiasmario.core.domain.search.usecase.SearchMusicUseCase
import com.dc.melodiasmario.core.model.botcontrol.BotControlCommandTypes
import com.dc.melodiasmario.core.model.playbackmonitor.CurrentPlaybackMonitorState
import com.dc.melodiasmario.core.model.playbackmonitor.RefreshTarget
import com.dc.melodiasmario.core.presentation.feedback.FeedbackOperation
import com.dc.melodiasmario.core.presentation.command.BotCommandCoordinator
import com.dc.melodiasmario.core.presentation.command.CommandLock
import com.dc.melodiasmario.core.presentation.feedback.emitSuccess
import com.dc.melodiasmario.core.presentation.job.PresentationJobHandler
import com.dc.melodiasmario.core.presentation.music.search.MusicSearchController
import com.dc.melodiasmario.core.presentation.playbackmonitor.PlaybackMonitorObserver
import com.dc.melodiasmario.core.realtime.screen.CommandRealtime
import com.dc.melodiasmario.feature.queue.presentation.command.QueueCommandHandler
import com.dc.melodiasmario.feature.queue.presentation.playlist.QueuePlaylistController
import com.dc.melodiasmario.feature.queue.presentation.playlist.QueuePlaylistSaveManager
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharedFlow
import kotlinx.coroutines.flow.SharingStarted.Companion.WhileSubscribed
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asSharedFlow
import kotlinx.coroutines.flow.onCompletion
import kotlinx.coroutines.flow.onStart
import kotlinx.coroutines.flow.stateIn
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch
import org.koin.core.annotation.KoinViewModel

/**
 * Coordinates queue events, observable UI state, and one-time effects.
 */
@KoinViewModel
class QueueViewModel(
    private val getCurrentUserUseCase: GetCurrentUserUseCase,
    private val observeCurrentPlaybackMonitorUseCase: ObserveCurrentPlaybackMonitorUseCase,
    private val startCurrentPlaybackMonitorUseCase: StartCurrentPlaybackMonitorUseCase,
    private val refreshCurrentPlaybackMonitorUseCase: RefreshCurrentPlaybackMonitorUseCase,
    private val commandRealtime: CommandRealtime,
    private val addToQueueUseCase: AddToQueueUseCase,
    private val removeFromQueueUseCase: RemoveFromQueueUseCase,
    private val clearQueueUseCase: ClearQueueUseCase,
    private val shuffleQueueUseCase: ShuffleQueueUseCase,
    private val moveTrackToIndexUseCase: MoveTrackToIndexUseCase,
    private val queuePlaylistSaveManager: QueuePlaylistSaveManager,
    private val getMusicSearchCapabilitiesUseCase: GetMusicSearchCapabilitiesUseCase,
    private val searchMusicUseCase: SearchMusicUseCase,
    private val observeBotCommandStatusUseCase: ObserveBotCommandStatusUseCase
) : ViewModel() {
    private val _uiState = MutableStateFlow(value = QueueUiState())

    /**
     * Read-only presentation state observed by UI consumers.
     */
    val uiState: StateFlow<QueueUiState> = _uiState.onStart {
        playbackMonitorObserver.start()
    }
        .onCompletion {
            playbackMonitorObserver.stop()
        }
        .stateIn(
            scope = viewModelScope,
            started = WhileSubscribed(),
            initialValue = QueueUiState()
        )
    private val events = MutableSharedFlow<QueueEvent>(extraBufferCapacity = 64)
    private val playbackMonitorObserver = PlaybackMonitorObserver(
        coroutineScope = viewModelScope,
        observePlayback = observeCurrentPlaybackMonitorUseCase::invoke,
        onPlayback = ::updatePlayback
    )

    private val _effect = MutableSharedFlow<QueueEffect>()

    /**
     * One-time presentation outcomes observed by UI consumers.
     */
    val effect: SharedFlow<QueueEffect> = _effect.asSharedFlow()

    private var currentGuildId: String? = null
    private var currentUserId: String? = null
    private val presentationJobHandler = PresentationJobHandler<JobKey>(coroutineScope = viewModelScope)
    private val commandLock = CommandLock(uiState = _uiState)

    private val botCommandCoordinator = BotCommandCoordinator(
        coroutineScope = viewModelScope,
        observeCommands = commandRealtime::events,
        currentUserIdProvider = { currentUserId },
        observeCommandStatus = observeBotCommandStatusUseCase::invoke
    )

    private val queueCommandHandler = QueueCommandHandler(
        addToQueueUseCase = addToQueueUseCase,
        removeFromQueueUseCase = removeFromQueueUseCase,
        clearQueueUseCase = clearQueueUseCase,
        shuffleQueueUseCase = shuffleQueueUseCase,
        moveTrackToIndexUseCase = moveTrackToIndexUseCase,
        uiState = _uiState,
        effects = _effect,
        currentGuildIdProvider = { currentGuildId },
        onTrackPendingCommand = { command ->
            botCommandCoordinator.handleCompletion(
                command = command,
                onSucceeded = {
                    _effect.emitSuccess(
                        value = QueueEffect.Message.BotCommandSucceeded(commandType = command.type),
                        operation = FeedbackOperation.fromCommand(commandType = command.type)
                    )
                },
                onFailed = { errorKey ->
                    if (command.type == BotControlCommandTypes.MOVE_TO_INDEX && observeCurrentPlaybackMonitorUseCase().value.isConnected) {
                        refreshCurrentPlaybackMonitorUseCase(targets = setOf(RefreshTarget.Queue))
                    }

                    _effect.emit(
                        value = QueueEffect.Message.BotCommandFailed(
                            commandType = command.type,
                            errorKey = errorKey
                        )
                    )
                },
                onTimedOut = {
                    if (observeCurrentPlaybackMonitorUseCase().value.isConnected) {
                        refreshCurrentPlaybackMonitorUseCase(targets = RefreshTarget.forCommand(type = command.type))
                    }

                    _effect.emit(value = QueueEffect.Message.BotCommandTimedOut)
                },
                onCompleted = {
                    val monitor = observeCurrentPlaybackMonitorUseCase().value

                    if (monitor.guildId == currentGuildId && !monitor.isConnected) {
                        refreshCurrentPlaybackMonitorUseCase(targets = RefreshTarget.forCommand(type = command.type))
                    }
                }
            )
        },
        onCloseDialog = ::closeDialog,
        onMoveFailed = { refreshCurrentPlaybackMonitorUseCase(targets = setOf(RefreshTarget.Queue)) }
    )

    private val musicSearchController = MusicSearchController(
        getCapabilities = getMusicSearchCapabilitiesUseCase::invoke,
        searchMusic = searchMusicUseCase::invoke,
        uiState = _uiState,
        effects = _effect,
        failureEffect = QueueEffect.Message.SearchFailed,
        coroutineScope = viewModelScope,
        currentGuildIdProvider = { currentGuildId }
    )

    private val queuePlaylistController = QueuePlaylistController(
        queuePlaylistSaveManager = queuePlaylistSaveManager,
        uiState = _uiState,
        effects = _effect,
        currentGuildIdProvider = { currentGuildId },
        onCloseDialog = ::closeDialog
    )

    init {
        collectEvents()
    }

    /**
     * Submits a user or lifecycle event to the feature event-processing flow.
     */
    fun onEvent(event: QueueEvent) {
        viewModelScope.launch {
            events.emit(value = event)
        }
    }

    private suspend fun dispatchEvent(event: QueueEvent) {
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

    private suspend fun handleEvent(event: QueueEvent) {
        when (event) {
            is QueueEvent.LoadQueue -> loadQueue(guildId = event.guildId)

            QueueEvent.RefreshClicked -> refreshClicked()

            QueueEvent.GuildClicked -> {
                _effect.emit(value = QueueEffect.Navigation.GuildSelector)
            }

            QueueEvent.AddMusicClicked -> addMusicClicked()

            QueueEvent.MoreClicked -> {
                openDialog(dialog = QueueDialog.MoreActions)
            }

            QueueEvent.DialogDismissed -> {

                if (!_uiState.value.isCommandInFlight) {
                    closeDialog()
                }
            }

            is QueueEvent.ManualDraftChanged -> {
                updateManualDraft(value = event.value)
            }

            is QueueEvent.AddMusicModeChanged -> musicSearchController.updateMode(mode = event.mode)

            is QueueEvent.SearchQueryChanged -> {
                musicSearchController.onQueryChanged(query = event.query)
            }

            QueueEvent.SearchSubmitted -> musicSearchController.submit()

            QueueEvent.SearchRetryClicked -> musicSearchController.retry()

            QueueEvent.SearchNextPageRequested -> musicSearchController.loadNextPage()

            QueueEvent.SearchCapabilitiesRetryClicked -> musicSearchController.loadCapabilities()

            is QueueEvent.SearchProviderChanged -> musicSearchController.onProviderChanged(providerId = event.providerId)

            is QueueEvent.SearchKindChanged -> musicSearchController.onKindChanged(kind = event.kind)

            is QueueEvent.SearchResultClicked -> musicSearchController.selectResult(resultId = event.resultId)

            QueueEvent.MakePlaylistFromQueueClicked -> makePlaylistClicked()

            is QueueEvent.PlaylistNameChanged -> {
                _uiState.update { currentUiState ->
                    currentUiState.copy(
                        playlistNameDraft = event.value
                    )
                }
            }

            QueueEvent.ManualAddClicked,
            QueueEvent.SelectedSearchResultAddClicked,
            QueueEvent.ClearQueueClicked,
            QueueEvent.ShuffleQueueClicked,
            QueueEvent.CreatePlaylistConfirmed,
            is QueueEvent.RemoveTrackClicked,
            is QueueEvent.MoveTrackClicked -> {
                runCommandIfIdle { handleCommandEvent(event = event) }
            }
        }
    }

    private fun loadQueue(guildId: String) {

        if (currentGuildId != guildId) {
            clearCommandExecution()
            musicSearchController.resetForGuildChange(
                newGuildId = guildId,
                currentGuildId = currentGuildId
            )

            currentGuildId = guildId
            currentUserId = null

            _uiState.value = QueueUiState(guildId = guildId)
        }

        botCommandCoordinator.start(guildId = guildId)
        startCurrentPlaybackMonitorUseCase(guildId = guildId)

        updatePlayback(playback = observeCurrentPlaybackMonitorUseCase().value)

        loadCurrentUser()
    }

    private fun updatePlayback(playback: CurrentPlaybackMonitorState) {
        val guildId = currentGuildId ?: return

        if (playback.guildId != guildId) {
            return
        }

        val track = playback.currentTrack?.takeIf { currentTrack -> currentTrack.guildId == guildId }

        _uiState.update { currentUiState ->
            currentUiState.copy(
                isLoading = track == null && playback.isRefreshing,
                errorMessage = playback.errorMessage,
                guildName = track?.guildName.orEmpty(),
                guildIconUrl = track?.guildIconUrl,
                tracks = track?.queuedTracks.orEmpty(),
                displayTracks = track?.displayTracks.orEmpty()
            )
        }
    }

    private fun loadCurrentUser() {
        presentationJobHandler.launchLatest(key = JobKey.CurrentUser) {
            getCurrentUserUseCase()
                .collect { result ->
                    presentationJobHandler.ensureCurrent()

                    if (result is Resource.Success) {
                        currentUserId = result.data.id
                    }
                }
        }
    }

    private suspend fun addMusicClicked() {

        if (_uiState.value.isCommandInFlight) {
            return
        }

        openDialog(dialog = QueueDialog.AddMusic)
        musicSearchController.loadCapabilities()
    }

    private fun refreshClicked() {

        if (_uiState.value.isCommandInFlight) {
            return
        }

        closeDialog()

        _uiState.update { currentUiState -> currentUiState.copy(isLoading = currentUiState.tracks.isEmpty(), errorMessage = null) }

        refreshCurrentPlaybackMonitorUseCase()
    }

    private fun makePlaylistClicked() {

        if (_uiState.value.isCommandInFlight ||
            (_uiState.value.tracks.isEmpty() && _uiState.value.displayTracks.isEmpty())) {
            return
        }

        _uiState.update { currentUiState ->
            currentUiState.copy(
                dialog = QueueDialog.CreatePlaylist,
                playlistNameDraft = ""
            )
        }
    }

    private suspend fun handleCommandEvent(event: QueueEvent) {
        when (event) {
            QueueEvent.CreatePlaylistConfirmed -> {
                queuePlaylistController.createPlaylist()
            }

            else -> queueCommandHandler.handle(event)
        }
    }

    private suspend fun runCommandIfIdle(action: suspend () -> Unit) {

        if (!startCommandIfIdle()) {
            return
        }
        try {
            action()
        } finally {
            finishCommand()
        }
    }

    private fun startCommandIfIdle(): Boolean {

        if (currentGuildId == null || _uiState.value.isLoading) {
            return false
        }

        if (!commandLock.startIfIdle()) {
            return false
        }
        return true
    }

    private suspend fun finishCommand() {

        if (presentationJobHandler.isCurrent()) {
            commandLock.finish()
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

    private fun openDialog(dialog: QueueDialog) {
        _uiState.update { currentUiState -> currentUiState.copy(dialog = dialog) }
    }

    private fun closeDialog() {
        musicSearchController.clear()

        _uiState.update { currentUiState ->
            currentUiState.copy(
                dialog = QueueDialog.None,
                playlistNameDraft = ""
            )
        }
    }

    private fun clearCommandExecution() {
        presentationJobHandler.cancel(key = JobKey.Command)

        commandLock.finish()
    }

    override fun onCleared() {
        presentationJobHandler.cancelAll()
        botCommandCoordinator.clear()
        playbackMonitorObserver.stop()

        clearCommandExecution()
        musicSearchController.cancel()

        super.onCleared()
    }

    private enum class JobKey {
        CurrentUser,
        Command
    }
}
