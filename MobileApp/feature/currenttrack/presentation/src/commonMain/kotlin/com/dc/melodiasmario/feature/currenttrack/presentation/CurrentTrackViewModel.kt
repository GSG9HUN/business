package com.dc.melodiasmario.feature.currenttrack.presentation

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.dc.melodiasmario.core.commonui.music.validation.canSubmitMusicInput
import com.dc.melodiasmario.core.commonui.playbacknotification.PlaybackNotificationController
import com.dc.melodiasmario.core.domain.botcontrol.usecase.ObserveBotCommandStatusUseCase
import com.dc.melodiasmario.core.domain.currenttrack.usecase.NextTrackUseCase
import com.dc.melodiasmario.core.domain.currenttrack.usecase.PauseUseCase
import com.dc.melodiasmario.core.domain.currenttrack.usecase.PlayUseCase
import com.dc.melodiasmario.core.domain.currenttrack.usecase.PreviousTrackUseCase
import com.dc.melodiasmario.core.domain.currenttrack.usecase.SeekTrackUseCase
import com.dc.melodiasmario.core.domain.currenttrack.usecase.SetRepeatModeUseCase
import com.dc.melodiasmario.core.domain.currenttrack.usecase.SetVolumeUseCase
import com.dc.melodiasmario.core.domain.currentuser.usecase.GetCurrentUserUseCase
import com.dc.melodiasmario.core.domain.discovery.usecase.GetCurrentFavoriteUseCase
import com.dc.melodiasmario.core.domain.discovery.usecase.RemoveFavoriteUseCase
import com.dc.melodiasmario.core.domain.discovery.usecase.SaveCurrentFavoriteUseCase
import com.dc.melodiasmario.core.domain.musicstatus.usecase.GetMusicStatusUseCase
import com.dc.melodiasmario.core.domain.playbackmonitor.usecase.ObserveCurrentPlaybackMonitorUseCase
import com.dc.melodiasmario.core.domain.playbackmonitor.usecase.RefreshCurrentPlaybackMonitorUseCase
import com.dc.melodiasmario.core.domain.playbackmonitor.usecase.StartCurrentPlaybackMonitorUseCase
import com.dc.melodiasmario.core.domain.queue.usecase.AddToQueueUseCase
import com.dc.melodiasmario.core.domain.queue.usecase.ClearQueueUseCase
import com.dc.melodiasmario.core.domain.queue.usecase.MoveTrackToIndexUseCase
import com.dc.melodiasmario.core.domain.queue.usecase.RemoveFromQueueUseCase
import com.dc.melodiasmario.core.domain.queue.usecase.ShuffleQueueUseCase
import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveGuildRealtimeUseCase
import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveRealtimeConnectionStateUseCase
import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveUserRealtimeUseCase
import com.dc.melodiasmario.core.domain.search.usecase.GetMusicSearchCapabilitiesUseCase
import com.dc.melodiasmario.core.domain.search.usecase.SearchMusicUseCase
import com.dc.melodiasmario.core.model.botcontrol.BotControlCommandTypes
import com.dc.melodiasmario.core.model.musicstatus.MusicStatusPart
import com.dc.melodiasmario.core.model.playbackmonitor.CurrentPlaybackMonitorState
import com.dc.melodiasmario.core.model.playbackmonitor.RefreshTarget
import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
import com.dc.melodiasmario.core.presentation.command.BotCommandCoordinator
import com.dc.melodiasmario.core.presentation.command.CommandLock
import com.dc.melodiasmario.core.presentation.job.PresentationJobHandler
import com.dc.melodiasmario.core.presentation.music.mapper.toMusicStatusUiState
import com.dc.melodiasmario.core.presentation.music.search.MusicSearchController
import com.dc.melodiasmario.core.presentation.playbackmonitor.PlaybackMonitorObserver
import com.dc.melodiasmario.core.presentation.realtime.MusicStatusRefreshQueue
import com.dc.melodiasmario.core.presentation.realtime.RealtimeRefreshObserver
import com.dc.melodiasmario.core.presentation.realtime.favoriteChanges
import com.dc.melodiasmario.core.presentation.realtime.musicStatusChanges
import com.dc.melodiasmario.core.presentation.realtime.whileScreenVisible
import com.dc.melodiasmario.core.presentation.runAction
import com.dc.melodiasmario.feature.currenttrack.presentation.command.CurrentTrackCommandHandler
import com.dc.melodiasmario.feature.currenttrack.presentation.command.CurrentTrackFavoriteHandler
import com.dc.melodiasmario.feature.currenttrack.presentation.dialog.CurrentTrackDialog
import com.dc.melodiasmario.feature.currenttrack.presentation.state.CurrentTrackPlaybackUiState
import com.dc.melodiasmario.feature.currenttrack.presentation.state.CurrentTrackUiState
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharedFlow
import kotlinx.coroutines.flow.SharingStarted.Companion.WhileSubscribed
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asSharedFlow
import kotlinx.coroutines.flow.conflate
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.flow.onCompletion
import kotlinx.coroutines.flow.onEach
import kotlinx.coroutines.flow.onStart
import kotlinx.coroutines.flow.stateIn
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch
import org.koin.core.annotation.KoinViewModel

/**
 * Coordinates current track events, observable UI state, and one-time effects.
 */
@KoinViewModel
class CurrentTrackViewModel(
    private val getMusicStatusUseCase: GetMusicStatusUseCase,
    private val getCurrentUserUseCase: GetCurrentUserUseCase,
    private val getCurrentFavoriteUseCase: GetCurrentFavoriteUseCase,
    private val saveCurrentFavoriteUseCase: SaveCurrentFavoriteUseCase,
    private val removeFavoriteUseCase: RemoveFavoriteUseCase,
    private val addToQueueUseCase: AddToQueueUseCase,
    private val clearQueueUseCase: ClearQueueUseCase,
    private val nextTrackUseCase: NextTrackUseCase,
    private val previousTrackUseCase: PreviousTrackUseCase,
    private val playUseCase: PlayUseCase,
    private val pauseUseCase: PauseUseCase,
    private val setRepeatModeUseCase: SetRepeatModeUseCase,
    private val seekTrackUseCase: SeekTrackUseCase,
    private val setVolumeUseCase: SetVolumeUseCase,
    private val removeFromQueueUseCase: RemoveFromQueueUseCase,
    private val moveTrackToIndexUseCase: MoveTrackToIndexUseCase,
    private val shuffleQueueUseCase: ShuffleQueueUseCase,
    private val getMusicSearchCapabilitiesUseCase: GetMusicSearchCapabilitiesUseCase,
    private val searchMusicUseCase: SearchMusicUseCase,
    private val observeGuildRealtimeUseCase: ObserveGuildRealtimeUseCase,
    private val observeCurrentPlaybackMonitorUseCase: ObserveCurrentPlaybackMonitorUseCase,
    private val startCurrentPlaybackMonitorUseCase: StartCurrentPlaybackMonitorUseCase,
    private val refreshCurrentPlaybackMonitorUseCase: RefreshCurrentPlaybackMonitorUseCase,
    private val playbackNotificationController: PlaybackNotificationController,
    private val observeBotCommandStatusUseCase: ObserveBotCommandStatusUseCase,
    private val observeUserRealtimeUseCase: ObserveUserRealtimeUseCase,
    private val observeRealtimeConnectionStateUseCase: ObserveRealtimeConnectionStateUseCase
) : ViewModel() {
    private val _uiState = MutableStateFlow(value = CurrentTrackUiState())

    /**
     * Read-only presentation state observed by UI consumers.
     */
    val uiState: StateFlow<CurrentTrackUiState> = _uiState.onStart {
        playbackMonitorObserver.start()
    }
        .onCompletion {
            playbackMonitorObserver.stop()
        }
        .stateIn(
            scope = viewModelScope,
            started = WhileSubscribed(),
            initialValue = CurrentTrackUiState()
        )
    private val playbackMonitorObserver = PlaybackMonitorObserver(
        coroutineScope = viewModelScope,
        observePlayback = observeCurrentPlaybackMonitorUseCase::invoke,
        onPlayback = ::updatePlayback
    )
    private val events = MutableSharedFlow<CurrentTrackEvent>(extraBufferCapacity = 64)
    private val _effect = MutableSharedFlow<CurrentTrackEffect>()

    /**
     * One-time presentation outcomes observed by UI consumers.
     */
    val effect: SharedFlow<CurrentTrackEffect> = _effect.asSharedFlow()
    private val presentationJobHandler = PresentationJobHandler<JobKey>(coroutineScope = viewModelScope)
    private var musicStatusRequests = MusicStatusRefreshQueue()
    private var currentGuildId: String? = null
    private var currentUserId: String? = null

    private val commandLock = CommandLock(uiState = _uiState)
    private val botCommandCoordinator = BotCommandCoordinator(
        coroutineScope = viewModelScope,
        observeGuildRealtime = observeGuildRealtimeUseCase::invoke,
        currentUserIdProvider = { currentUserId },
        observeCommandStatus = observeBotCommandStatusUseCase::invoke
    )
    private val currentTrackFavoriteHandler = CurrentTrackFavoriteHandler(
        getCurrentFavoriteUseCase = getCurrentFavoriteUseCase,
        saveCurrentFavoriteUseCase = saveCurrentFavoriteUseCase,
        removeFavoriteUseCase = removeFavoriteUseCase,
        uiState = _uiState,
        effects = _effect,
        currentGuildIdProvider = { currentGuildId },
        coroutineScope = viewModelScope
    )
    private val currentTrackCommandHandler = CurrentTrackCommandHandler(
        addToQueueUseCase = addToQueueUseCase,
        clearQueueUseCase = clearQueueUseCase,
        nextTrackUseCase = nextTrackUseCase,
        previousTrackUseCase = previousTrackUseCase,
        playUseCase = playUseCase,
        pauseUseCase = pauseUseCase,
        setRepeatModeUseCase = setRepeatModeUseCase,
        seekTrackUseCase = seekTrackUseCase,
        setVolumeUseCase = setVolumeUseCase,
        removeFromQueueUseCase = removeFromQueueUseCase,
        moveTrackToIndexUseCase = moveTrackToIndexUseCase,
        shuffleQueueUseCase = shuffleQueueUseCase,
        uiState = _uiState,
        effects = _effect,
        currentGuildIdProvider = { currentGuildId },
        onTrackPendingCommand = { command ->
            botCommandCoordinator.handleCompletion(
                command = command,
                onSucceeded = {
                    val completionEffect = when (command.type) {
                        BotControlCommandTypes.Seek -> CurrentTrackEffect.Message.SeekSucceeded
                        BotControlCommandTypes.SetVolume -> CurrentTrackEffect.Message.VolumeSucceeded
                        else -> CurrentTrackEffect.Message.BotCommandSucceeded(commandType = command.type)
                    }
                    _effect.emit(value = completionEffect)
                },
                onFailed = { errorKey ->
                    if (command.type == BotControlCommandTypes.MoveToIndex && observeCurrentPlaybackMonitorUseCase().value.isConnected) {
                        refreshCurrentPlaybackMonitorUseCase(targets = setOf(RefreshTarget.Queue))
                    }

                    _effect.emit(
                        value = when (command.type) {
                            BotControlCommandTypes.Seek -> {
                                errorKey?.takeIf { receivedKey -> receivedKey == "playback_audio_outcome_unknown" }
                                    ?.let { CurrentTrackEffect.Message.SeekOutcomeUnknown }
                                    ?: CurrentTrackEffect.Message.SeekFailed
                            }

                            BotControlCommandTypes.SetVolume -> {
                                errorKey?.takeIf { receivedKey -> receivedKey == "playback_audio_outcome_unknown" }
                                    ?.let { CurrentTrackEffect.Message.VolumeOutcomeUnknown }
                                    ?: CurrentTrackEffect.Message.VolumeFailed
                            }

                            else -> {
                                CurrentTrackEffect.Message.BotCommandFailed(commandType = command.type, errorKey = errorKey)
                            }
                        }
                    )
                },
                onTimedOut = {
                    if (observeCurrentPlaybackMonitorUseCase().value.isConnected) {
                        refreshCurrentPlaybackMonitorUseCase(targets = RefreshTarget.forCommand(type = command.type))
                    }

                    when (command.type) {
                        BotControlCommandTypes.Seek -> {
                            _effect.emit(value = CurrentTrackEffect.Message.SeekOutcomeUnknown)
                        }

                        BotControlCommandTypes.SetVolume -> {
                            _effect.emit(value = CurrentTrackEffect.Message.VolumeOutcomeUnknown)
                        }
                    }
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
        failureEffect = CurrentTrackEffect.Message.SearchFailed,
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
    fun onEvent(event: CurrentTrackEvent) {
        viewModelScope.launch {
            events.emit(value = event)
        }
    }

    private suspend fun dispatchEvent(event: CurrentTrackEvent) {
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

    private suspend fun handleEvent(event: CurrentTrackEvent) {
        when (event) {
            CurrentTrackEvent.MusicStatusClicked -> {
                _uiState.update { currentUiState -> currentUiState.copy(showMusicStatus = true) }
                loadMusicStatus()
            }

            CurrentTrackEvent.MusicStatusDismissed -> _uiState.update { currentUiState ->
                currentUiState.copy(showMusicStatus = false)
            }

            CurrentTrackEvent.ServerSettingsClicked -> currentGuildId?.let { guildId ->
                _effect.emit(value = CurrentTrackEffect.Navigation.ServerSettings(guildId = guildId))
            }

            CurrentTrackEvent.FavoriteClicked -> currentTrackFavoriteHandler.toggleFavorite()
            is CurrentTrackEvent.LoadCurrentTrack -> {
                if (currentGuildId != event.guildId) {
                    presentationJobHandler.cancel(key = JobKey.MusicStatus)
                    musicStatusRequests = MusicStatusRefreshQueue()
                    presentationJobHandler.cancel(key = JobKey.Favorites)
                    presentationJobHandler.cancel(key = JobKey.FavoritesConnection)

                    clearCommandExecution()

                    musicSearchController.resetForGuildChange(
                        newGuildId = event.guildId,
                        currentGuildId = currentGuildId
                    )

                    currentGuildId = event.guildId
                    currentUserId = null

                    _uiState.value = CurrentTrackUiState(isLoading = true)

                    currentTrackFavoriteHandler.clear()
                }

                botCommandCoordinator.start(guildId = event.guildId)
                startCurrentPlaybackMonitorUseCase(guildId = event.guildId)
                playbackNotificationController.start(guildId = event.guildId)

                updatePlayback(playbackState = observeCurrentPlaybackMonitorUseCase().value)

                observeFavorites(guildId = event.guildId)
                observeMusicStatus(guildId = event.guildId)
                observeFavoritesConnection(guildId = event.guildId)

                loadCurrentUser()
                loadMusicStatus()
            }

            CurrentTrackEvent.SyncCurrentTrack -> refreshCurrentPlaybackMonitorUseCase()
            is CurrentTrackEvent.AddToQueueDraftChanged -> updateAddToQueueDraft(value = event.value)
            CurrentTrackEvent.RefreshClicked -> {
                loadMusicStatus()

                _uiState.update { currentUiState -> currentUiState.copy(isLoading = true, errorMessage = null) }
                refreshCurrentPlaybackMonitorUseCase()
            }

            CurrentTrackEvent.GuildClicked -> _effect.emit(value = CurrentTrackEffect.Navigation.GuildSelector)
            CurrentTrackEvent.ProfileClicked -> _effect.emit(value = CurrentTrackEffect.Navigation.Profile)
            CurrentTrackEvent.DiscoveryClicked -> currentGuildId?.let { guildId ->
                _effect.emit(value = CurrentTrackEffect.Navigation.Discovery(guildId = guildId))
            }

            CurrentTrackEvent.AudioEffectsClicked -> currentGuildId?.let { guildId ->
                _effect.emit(value = CurrentTrackEffect.Navigation.AudioEffect(guildId = guildId))
            }

            CurrentTrackEvent.AddToQueueClicked -> {
                openDialog(dialog = CurrentTrackDialog.AddToQueue)
                musicSearchController.loadCapabilities()
            }

            CurrentTrackEvent.AddToQueueConfirmed -> runCommandIfIdle { handleCommandEvent(event = event) }
            CurrentTrackEvent.DialogDismissed -> closeDialog()
            is CurrentTrackEvent.RemoveFromQueueClicked -> runCommandIfIdle {
                handleCommandEvent(event = event)
            }

            CurrentTrackEvent.ClearQueueClicked -> runCommandIfIdle { handleCommandEvent(event = event) }
            CurrentTrackEvent.MoreClicked -> openDialog(dialog = CurrentTrackDialog.MoreActions)
            is CurrentTrackEvent.VolumeRequested -> runCommandIfIdle { handleCommandEvent(event = event) }
            is CurrentTrackEvent.SeekRequested -> runCommandIfIdle { handleCommandEvent(event = event) }
            CurrentTrackEvent.NextClicked -> runCommandIfIdle { handleCommandEvent(event = event) }
            CurrentTrackEvent.PreviousClicked -> runCommandIfIdle { handleCommandEvent(event = event) }
            CurrentTrackEvent.RepeatClicked -> runCommandIfIdle { handleCommandEvent(event = event) }
            CurrentTrackEvent.ShuffleClicked -> runCommandIfIdle { handleCommandEvent(event = event) }
            CurrentTrackEvent.PlayPauseClicked -> runCommandIfIdle { handleCommandEvent(event = event) }
            is CurrentTrackEvent.MoveToIndexClicked -> runCommandIfIdle { handleCommandEvent(event = event) }
            is CurrentTrackEvent.SearchQueryChanged -> musicSearchController.onQueryChanged(query = event.query)
            is CurrentTrackEvent.SearchProviderChanged -> musicSearchController.onProviderChanged(providerId = event.providerId)
            is CurrentTrackEvent.SearchKindChanged -> musicSearchController.onKindChanged(kind = event.kind)
            CurrentTrackEvent.SearchSubmitted -> musicSearchController.submit()
            CurrentTrackEvent.SearchRetryClicked -> musicSearchController.retry()
            CurrentTrackEvent.SearchNextPageRequested -> musicSearchController.loadNextPage()
            is CurrentTrackEvent.SearchResultClicked -> musicSearchController.selectResult(resultId = event.resultId)
            CurrentTrackEvent.SelectedSearchResultAddClicked -> runCommandIfIdle {
                handleCommandEvent(event = event)
            }

            CurrentTrackEvent.SearchCapabilitiesRetryClicked -> musicSearchController.loadCapabilities()
            is CurrentTrackEvent.AddMusicModeChanged -> musicSearchController.updateMode(mode = event.mode)
        }
    }

    private suspend fun handleCommandEvent(event: CurrentTrackEvent) {
        currentTrackCommandHandler.handle(event)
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

    private fun loadCurrentUser() {
        presentationJobHandler.launchLatest(key = JobKey.CurrentUser) {
            getCurrentUserUseCase().onEach {
                presentationJobHandler.ensureCurrent()
            }
                .runAction(
                    uiState = _uiState,
                    effects = _effect,
                    onSuccessWithData = { currentUiState, currentUser ->
                        currentUiState.copy(
                            header = currentUiState.header.copy(
                                profileName = currentUser.displayName,
                                profileAvatarUrl = currentUser.avatarUrl
                            )
                        )
                    },
                    afterSuccessWithData = { currentUser -> currentUserId = currentUser.id }
                )
        }
    }

    private fun updateAddToQueueDraft(value: String) {
        _uiState.update { currentUiState ->
            currentUiState.copy(
                addMusic = currentUiState.addMusic.copy(
                    manualDraft = value,
                    canSubmitManual = value.canSubmitMusicInput()
                )
            )
        }
    }

    private fun openDialog(dialog: CurrentTrackDialog) {
        _uiState.update { currentUiState -> currentUiState.copy(dialog = dialog) }
    }

    private fun closeDialog() {
        musicSearchController.clear()
        _uiState.update { currentUiState ->
            currentUiState.copy(
                dialog = CurrentTrackDialog.None,
                addMusic = currentUiState.addMusic.copy(
                    manualDraft = "",
                    canSubmitManual = false,
                    isManualLoading = false
                )
            )
        }
    }

    private fun clearCommandExecution() {
        presentationJobHandler.cancel(key = JobKey.Command)
        commandLock.finish()
    }

    override fun onCleared() {
        currentTrackFavoriteHandler.clear()
        presentationJobHandler.cancelAll()
        botCommandCoordinator.clear()
        playbackMonitorObserver.stop()
        clearCommandExecution()
        musicSearchController.cancel()
        super.onCleared()
    }

    private fun updatePlayback(playbackState: CurrentPlaybackMonitorState) {
        val guildId = currentGuildId ?: return

        if (playbackState.guildId != guildId) {
            return
        }

        val track = playbackState.currentTrack?.takeIf { currentTrack -> currentTrack.guildId == guildId }
        _uiState.update { value ->
            value.copy(
                isLoading = track == null && playbackState.isRefreshing,
                errorMessage = playbackState.errorMessage.takeIf { track == null },
                header = value.header.copy(
                    guildName = track?.guildName.orEmpty(),
                    guildIconUrl = track?.guildIconUrl,
                    guildBotStatus = track?.guildBotStatus ?: value.header.guildBotStatus
                ),
                playback = track?.let {
                    value.playback.copy(
                        currentTrack = it,
                        isPlaying = it.isPlaying,
                        repeatMode = it.repeatMode,
                        isConnected = playbackState.isConnected
                    )
                } ?: CurrentTrackPlaybackUiState(),
                queue = value.queue.copy(
                    tracks = track?.queuedTracks.orEmpty(),
                    displayTracks = track?.displayTracks.orEmpty()
                )
            )
        }
        currentTrackFavoriteHandler.loadFavoriteStatus()
    }

    private fun loadMusicStatus(parts: Set<MusicStatusPart> = MusicStatusPart.entries.toSet()) {
        val selectedGuildId = currentGuildId ?: return
        val requests = musicStatusRequests
        requests.request(parts = parts)

        presentationJobHandler.launchIfIdle(key = JobKey.MusicStatus) {
            requests.drain { pending, previous ->
                getMusicStatusUseCase(guildId = selectedGuildId, parts = pending, previous = previous)
                    .onEach { presentationJobHandler.ensureCurrent() }
                    .runAction(
                        uiState = _uiState,
                        effects = _effect,
                        onLoading = { state -> state.copy(isMusicStatusLoading = true) },
                        onSuccessWithData = { state, status ->
                            state.copy(musicStatus = status.toMusicStatusUiState(), isMusicStatusLoading = false)
                        },
                        afterSuccessWithData = { status -> requests.confirm(status = status) },
                        onError = { state, _ -> state.copy(musicStatus = null, isMusicStatusLoading = false) }
                    )
            }
        }
    }

    private fun observeFavorites(guildId: String) {
        presentationJobHandler.launchLatest(key = JobKey.Favorites) {
            observeUserRealtimeUseCase(topic = RealtimeTopic.Favorites)
                .favoriteChanges()
                .conflate()
                .onEach { _uiState.first { state -> !state.favorite.isLoading } }
                .whileScreenVisible(isVisible = isScreenVisible)
                .collect {
                    presentationJobHandler.ensureCurrent()

                    if (currentGuildId == guildId && _uiState.value.favorite.trackUri != null) {
                        currentTrackFavoriteHandler.loadFavoriteStatus(force = true)
                    }
                }
        }
    }

    private fun observeFavoritesConnection(guildId: String) {
        presentationJobHandler.launchLatest(key = JobKey.FavoritesConnection) {
            // The gateway sends ServerSettingsChanged on join. Favorites need their own catch-up.
            val refreshFavorites: suspend () -> Unit = { _uiState.first { currentTrackState -> !currentTrackState.favorite.isLoading }

                if (currentGuildId == guildId && _uiState.value.favorite.trackUri != null) {
                    currentTrackFavoriteHandler.loadFavoriteStatus(force = true)
                }
            }

            realtimeRefreshObserver.observeWhileVisible(isVisible = isScreenVisible, onReconnect = refreshFavorites) {
                if (currentGuildId == guildId && !_uiState.value.isMusicStatusLoading) {
                    loadMusicStatus()
                }

                refreshFavorites()
            }
        }
    }

    private fun observeMusicStatus(guildId: String) {
        presentationJobHandler.launchLatest(key = JobKey.MusicStatusEvents) {
            observeGuildRealtimeUseCase(guildId = guildId, topics = setOf(RealtimeTopic.AudioEffects, RealtimeTopic.Settings))
                .musicStatusChanges()
                .whileScreenVisible(isVisible = isScreenVisible)
                .collect { parts ->
                    presentationJobHandler.ensureCurrent()

                    if (currentGuildId == guildId) {
                        loadMusicStatus(parts = parts)
                    }
                }
        }
    }

    private companion object {
        const val FALLBACK_INTERVAL_MILLIS = 30_000L
    }

    private enum class JobKey {
        MusicStatus,
        CurrentUser,
        Command,
        Favorites,
        FavoritesConnection,
        MusicStatusEvents
    }
}
