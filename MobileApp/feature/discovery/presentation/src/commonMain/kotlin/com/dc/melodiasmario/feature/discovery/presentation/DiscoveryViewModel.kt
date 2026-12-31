package com.dc.melodiasmario.feature.discovery.presentation

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.dc.melodiasmario.core.domain.botcontrol.usecase.ObserveBotCommandStatusUseCase
import com.dc.melodiasmario.core.domain.currenttrack.usecase.NextTrackUseCase
import com.dc.melodiasmario.core.domain.currenttrack.usecase.PauseUseCase
import com.dc.melodiasmario.core.domain.currenttrack.usecase.PlayUseCase
import com.dc.melodiasmario.core.domain.currenttrack.usecase.SeekTrackUseCase
import com.dc.melodiasmario.core.domain.currentuser.usecase.GetCurrentUserUseCase
import com.dc.melodiasmario.core.domain.discovery.usecase.GetDiscoveryUseCase
import com.dc.melodiasmario.core.domain.discovery.usecase.RemoveFavoriteUseCase
import com.dc.melodiasmario.core.domain.musicstatus.usecase.GetMusicStatusUseCase
import com.dc.melodiasmario.core.domain.playbackmonitor.usecase.ObserveCurrentPlaybackMonitorUseCase
import com.dc.melodiasmario.core.domain.playbackmonitor.usecase.RefreshCurrentPlaybackMonitorUseCase
import com.dc.melodiasmario.core.domain.playbackmonitor.usecase.StartCurrentPlaybackMonitorUseCase
import com.dc.melodiasmario.core.domain.queue.usecase.AddToQueueUseCase
import com.dc.melodiasmario.core.model.discovery.DiscoveryPage
import com.dc.melodiasmario.core.model.discovery.DiscoverySection
import com.dc.melodiasmario.core.model.musicstatus.MusicStatusPart
import com.dc.melodiasmario.core.model.playbackmonitor.CurrentPlaybackMonitorState
import com.dc.melodiasmario.core.model.playbackmonitor.RefreshTarget
import com.dc.melodiasmario.core.presentation.feedback.FeedbackOperation
import com.dc.melodiasmario.core.presentation.command.BotCommandCoordinator
import com.dc.melodiasmario.core.presentation.command.CommandLock
import com.dc.melodiasmario.core.presentation.feedback.emitSuccess
import com.dc.melodiasmario.core.presentation.job.PresentationJobHandler
import com.dc.melodiasmario.core.presentation.music.mapper.toMusicStatusUiState
import com.dc.melodiasmario.core.presentation.playbackmonitor.PlaybackMonitorObserver
import com.dc.melodiasmario.core.presentation.runAction
import com.dc.melodiasmario.core.realtime.events.MusicStatusRefreshQueue
import com.dc.melodiasmario.core.realtime.screen.CommandRealtime
import com.dc.melodiasmario.core.realtime.screen.PlayerRealtime
import com.dc.melodiasmario.feature.discovery.presentation.command.DiscoveryCommandHandler
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharedFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asSharedFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.flow.onEach
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch
import org.koin.core.annotation.KoinViewModel

/** Coordinates source-bound discovery reads, lyrics timing, command locking and one-time effects. */
@KoinViewModel
class DiscoveryViewModel(
    private val getMusicStatusUseCase: GetMusicStatusUseCase,
    private val getDiscoveryUseCase: GetDiscoveryUseCase,
    private val getCurrentUserUseCase: GetCurrentUserUseCase,
    private val addToQueueUseCase: AddToQueueUseCase,
    private val nextTrackUseCase: NextTrackUseCase,
    private val pauseUseCase: PauseUseCase,
    private val playUseCase: PlayUseCase,
    private val seekTrackUseCase: SeekTrackUseCase,
    private val removeFavoriteUseCase: RemoveFavoriteUseCase,
    private val startCurrentPlaybackMonitorUseCase: StartCurrentPlaybackMonitorUseCase,
    private val refreshCurrentPlaybackMonitorUseCase: RefreshCurrentPlaybackMonitorUseCase,
    private val observeCurrentPlaybackMonitorUseCase: ObserveCurrentPlaybackMonitorUseCase,
    private val commandRealtime: CommandRealtime,
    private val observeBotCommandStatusUseCase: ObserveBotCommandStatusUseCase,
    private val realtime: PlayerRealtime
) : ViewModel() {
    private val _uiState = MutableStateFlow(value = DiscoveryUiState())

    /** Read-only screen state observed by the Route. */
    val uiState: StateFlow<DiscoveryUiState> = _uiState.asStateFlow()

    private val playbackState: StateFlow<CurrentPlaybackMonitorState> = observeCurrentPlaybackMonitorUseCase()
    private val events = MutableSharedFlow<DiscoveryEvent>(extraBufferCapacity = 64)
    private val _effect = MutableSharedFlow<DiscoveryEffect>()

    /** One-time feedback observed by the Route. */
    val effect: SharedFlow<DiscoveryEffect> = _effect.asSharedFlow()
    private var musicStatusRequests = MusicStatusRefreshQueue()
    private var currentGuildId: String? = null
    private var currentUserId: String? = null
    private var currentSourceUri: String? = null
    private var page: Int = 1
    private var hasPlaybackSource = false
    private val presentationJobHandler = PresentationJobHandler<JobKey>(coroutineScope = viewModelScope)
    private val commandLock = CommandLock(uiState = _uiState)
    private val botCommandCoordinator = BotCommandCoordinator(
        coroutineScope = viewModelScope,
        observeCommands = commandRealtime::events,
        currentUserIdProvider = { currentUserId },
        observeCommandStatus = observeBotCommandStatusUseCase::invoke
    )
    private val playbackMonitorObserver = PlaybackMonitorObserver(
        coroutineScope = viewModelScope,
        observePlayback = observeCurrentPlaybackMonitorUseCase::invoke,
        onPlayback = ::updatePlayback
    )
    private val discoveryCommandHandler = DiscoveryCommandHandler(
        addToQueueUseCase = addToQueueUseCase,
        nextTrackUseCase = nextTrackUseCase,
        pauseUseCase = pauseUseCase,
        playUseCase = playUseCase,
        seekTrackUseCase = seekTrackUseCase,
        removeFavoriteUseCase = removeFavoriteUseCase,
        uiState = _uiState,
        effects = _effect,
        currentGuildIdProvider = { currentGuildId },
        currentPlaybackProvider = { playbackState.value },
        ensureCommandActive = { presentationJobHandler.ensureCurrent() },
        onTrackPendingCommand = { command, successEffect ->
            botCommandCoordinator.handleCompletion(
                command = command,
                onSucceeded = {
                    _effect.emitSuccess(
                        value = successEffect,
                        operation = FeedbackOperation.fromCommand(commandType = command.type)
                    )
                },
                onFailed = { _effect.emit(value = DiscoveryEffect.Message.Failed) },
                onTimedOut = {
                    if (playbackState.value.isConnected) {
                        refreshCurrentPlaybackMonitorUseCase(targets = RefreshTarget.forCommand(type = command.type))
                    }

                    _effect.emit(value = DiscoveryEffect.Message.OutcomeUnknown)
                },
                onCompleted = {
                    val monitor = playbackState.value

                    if (monitor.guildId == currentGuildId && !monitor.isConnected) {
                        refreshCurrentPlaybackMonitorUseCase(targets = RefreshTarget.forCommand(type = command.type))
                    }
                }
            )
        },
        onFavoritesChanged = {
            if (_uiState.value.section == DiscoverySection.Favorites) {
                load(append = false)
            }
        }
    )

    private val isScreenVisible = MutableStateFlow(value = false)

    init {
        collectEvents()
    }

    /** Updates whether screen-specific synchronization is allowed. */
    fun setScreenVisible(visible: Boolean) {
        isScreenVisible.value = visible

        when {
            visible && currentGuildId != null -> playbackMonitorObserver.start()

            else -> playbackMonitorObserver.stop()
        }
    }

    private fun loadDiscovery(guildId: String, initialSection: DiscoverySection, restoreSection: Boolean) {
        if (currentGuildId == guildId) {
            if (!restoreSection && _uiState.value.section != initialSection) {
                selectSection(section = initialSection)
            }

            return
        }

        clearSession()

        currentGuildId = guildId
        _uiState.value = DiscoveryUiState(
            section = initialSection
        )

        botCommandCoordinator.start(guildId = guildId)
        startCurrentPlaybackMonitorUseCase(guildId = guildId)

        if (initialSection == DiscoverySection.Favorites) {
            load(append = false)
        }

        if (isScreenVisible.value) {
            playbackMonitorObserver.start()
        }

        observeFavorites(guildId = guildId)
        observeMusicStatus(guildId = guildId)
        observeConnection(guildId = guildId)

        presentationJobHandler.launchLatest(key = JobKey.CurrentUser) {
            getCurrentUserUseCase().onEach { presentationJobHandler.ensureCurrent() }
                .runAction(
                    uiState = _uiState,
                    effects = _effect,
                    afterSuccessWithData = { currentUser -> currentUserId = currentUser.id }
                )
        }
    }

    private fun clearSession() {
        presentationJobHandler.cancelAll()
        musicStatusRequests = MusicStatusRefreshQueue()
        playbackMonitorObserver.stop()
        botCommandCoordinator.clear()
        commandLock.finish()
        hasPlaybackSource = false
        currentGuildId = null
        currentUserId = null
        currentSourceUri = null
    }

    /** Queues UI intentions; serialized dispatch acquires mutation locks before launching command work. */
    fun onEvent(event: DiscoveryEvent) {
        viewModelScope.launch {
            events.emit(value = event)
        }
    }

    private suspend fun dispatchEvent(event: DiscoveryEvent) {
        when {
            event.isCommandEvent() -> {
                if (currentGuildId == null || !commandLock.startIfIdle()) {
                    return
                }

                presentationJobHandler.launchLatest(key = JobKey.Command) {
                    try {
                        discoveryCommandHandler.handle(event = event)
                    } finally {
                        if (presentationJobHandler.isCurrent()) {
                            commandLock.finish()
                        }
                    }
                }
            }

            else -> handleEvent(event = event)
        }
    }

    private fun collectEvents() {
        viewModelScope.launch {
            events.collect { event -> dispatchEvent(event = event) }
        }
    }

    private suspend fun handleEvent(event: DiscoveryEvent) {
        when (event) {
            DiscoveryEvent.BackClicked -> _effect.emit(value = DiscoveryEffect.Navigation.Back)

            DiscoveryEvent.MusicStatusClicked -> {
                _uiState.update { currentUiState -> currentUiState.copy(showMusicStatus = true) }
                loadMusicStatus()
            }

            DiscoveryEvent.MusicStatusDismissed -> _uiState.update { currentUiState ->
                currentUiState.copy(showMusicStatus = false)
            }

            DiscoveryEvent.ServerSettingsClicked -> _effect.emit(value = DiscoveryEffect.Navigation.ServerSettings)
            is DiscoveryEvent.LoadDiscovery -> loadDiscovery(
                guildId = event.guildId,
                initialSection = event.initialSection,
                restoreSection = event.restoreSection
            )
            is DiscoveryEvent.SelectSection -> selectSection(section = event.section)

            DiscoveryEvent.Refresh -> {
                if (_uiState.value.showMusicStatus) {
                    loadMusicStatus()
                }

                refreshCurrentPlaybackMonitorUseCase()
                load(append = false)
            }

            DiscoveryEvent.NextPage -> {
                if (_uiState.value.content.hasMore && !_uiState.value.isLoading) {
                    load(append = true)
                }
            }

            else -> {}
        }
    }

    private fun selectSection(section: DiscoverySection) {
        _uiState.update { discoveryState -> discoveryState.copy(section = section) }
        load(append = false)
    }

    private fun updatePlayback(playbackState: CurrentPlaybackMonitorState) {
        if (playbackState.guildId != currentGuildId) {
            return
        }

        val playback = playbackState.currentTrack?.takeIf { snapshot -> snapshot.guildId == currentGuildId }
        _uiState.update { discoveryState ->
            val previous = discoveryState.currentTrack
            val samePosition = previous?.currentTrack?.playbackOperationId == playback?.currentTrack?.playbackOperationId
                && previous?.currentTrack?.id == playback?.currentTrack?.id
                && previous?.positionSeconds == playback?.positionSeconds
                && previous?.updatedAtUtc == playback?.updatedAtUtc
                && previous?.isPlaying == playback?.isPlaying
                && previous?.isPaused == playback?.isPaused
            discoveryState.copy(
                currentTrack = playback,
                lyricsPlayback = when {
                    playback?.currentTrack == null -> null
                    samePosition -> discoveryState.lyricsPlayback
                    else -> LyricsPlayback(
                        positionSeconds = playback.positionSeconds,
                        receivedAtMillis = playbackState.lastUpdatedAtMillis,
                        advancing = playback.isPlaying && !playback.isPaused
                    )
                },
                isConnected = playbackState.isConnected
            )
        }

        if (playbackState.isRefreshing && playbackState.currentTrack?.currentTrack == null) {
            return
        }

        val sourceUri = playback?.currentTrack?.id

        if (hasPlaybackSource && sourceUri == currentSourceUri) {
            return
        }

        hasPlaybackSource = true
        currentSourceUri = sourceUri

        if (_uiState.value.section != DiscoverySection.Favorites) {
            load(append = false)
        }
    }

    private fun load(append: Boolean) {
        val requestedGuildId = currentGuildId ?: return
        val section = _uiState.value.section
        val requestedPage = if (append) page + 1 else 1
        val sourceTrack = playbackState.value.takeIf { playback -> playback.guildId == requestedGuildId }
            ?.currentTrack?.currentTrack
        val recommendationBannerUiState = sourceTrack?.takeIf { section == DiscoverySection.Recommendations }
            ?.let { recommendationSource ->
                RecommendationBannerUiState(
                    sourceTrackUri = recommendationSource.id,
                    sourceTrackTitle = recommendationSource.title,
                    sourceArtworkUrl = recommendationSource.thumbnailUrl
                )
            }
        _uiState.update { currentUiState ->
            currentUiState.copy(
                isLoading = true,
                hasError = false,
                content = currentUiState.content.takeIf { append }
                    ?: DiscoveryPage(),
                recommendationBanner = recommendationBannerUiState
            )
        }
        presentationJobHandler.launchLatest(key = JobKey.Page) {
            getDiscoveryUseCase(guildId = requestedGuildId, section = section, page = requestedPage).onEach {
                presentationJobHandler.ensureCurrent()
            }
                .runAction(
                    uiState = _uiState,
                    effects = _effect,
                    onError = { currentUiState, _ -> pageFailed(uiState = currentUiState) },
                    onSuccessWithData = { currentUiState, content ->
                        when {
                            !matchesSource(
                                section = section,
                                content = content,
                                requestedUri = sourceTrack?.id,
                                guildId = requestedGuildId
                            ) -> pageFailed(uiState = currentUiState)

                            else -> currentUiState.copy(
                                content = currentUiState.content.takeIf { append }
                                    ?.let { previousContent ->
                                        content.copy(
                                            tracks = (previousContent.tracks + content.tracks)
                                                .distinctBy { track -> track.id }
                                        )
                                    }
                                    ?: content,
                                isLoading = false,
                                hasError = false,
                                recommendationBanner = recommendationBannerUiState.takeIf { content.tracks.isNotEmpty() }
                            )
                        }
                    },
                    afterSuccess = {
                        if (!_uiState.value.hasError) {
                            page = requestedPage
                        }
                    }
                )
        }
    }

    private fun matchesSource(section: DiscoverySection, content: DiscoveryPage, requestedUri: String?, guildId: String): Boolean {
        val needsSource = when (section) {
            DiscoverySection.Favorites -> false
            DiscoverySection.Recommendations -> content.tracks.isNotEmpty()
            DiscoverySection.Lyrics -> !content.text.isNullOrBlank() || content.lines.isNotEmpty()
        }

        if (!needsSource) {
            return true
        }

        val sourceUri = playbackState.value.takeIf { playback -> playback.guildId == guildId }
            ?.currentTrack?.currentTrack?.id
        return requestedUri != null && sourceUri == requestedUri
            && (content.trackUri == null || content.trackUri == requestedUri)
    }

    private fun pageFailed(uiState: DiscoveryUiState): DiscoveryUiState {
        return uiState.copy(isLoading = false, hasError = true, recommendationBanner = null)
    }

    private fun DiscoveryEvent.isCommandEvent(): Boolean = when (this) {
        is DiscoveryEvent.AddToQueue,
        is DiscoveryEvent.RemoveFavorite,
        is DiscoveryEvent.SeekToLyric,
        DiscoveryEvent.Skip,
        DiscoveryEvent.PlayPause -> true

        else -> false
    }

    override fun onCleared() {
        clearSession()
        super.onCleared()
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
            realtime.favorites(isVisible = isScreenVisible) {
                _uiState.first { state -> !state.isCommandInFlight }
            }.collect {
                presentationJobHandler.ensureCurrent()

                if (currentGuildId == guildId && _uiState.value.section == DiscoverySection.Favorites) {
                    load(append = false)
                }
            }
        }
    }

    private fun observeConnection(guildId: String) {
        presentationJobHandler.launchLatest(key = JobKey.Connection) {
            // The gateway sends ServerSettingsChanged on join. Favorites need their own catch-up.
            val refreshFavorites: suspend () -> Unit = { _uiState.first { discoveryState -> !discoveryState.isLoading && !discoveryState.isCommandInFlight }

                if (currentGuildId == guildId && _uiState.value.section == DiscoverySection.Favorites) {
                    load(append = false)
                }
            }

            realtime.fallback.observeWhileVisible(isVisible = isScreenVisible, onReconnect = refreshFavorites) {
                if (currentGuildId == guildId && !_uiState.value.isMusicStatusLoading && _uiState.value.showMusicStatus) {
                    loadMusicStatus()
                }

                refreshFavorites()
            }
        }
    }

    private fun observeMusicStatus(guildId: String) {
        presentationJobHandler.launchLatest(key = JobKey.MusicStatusEvents) {
            realtime.musicStatus(guildId = guildId, isVisible = isScreenVisible)
                .collect { parts ->
                    presentationJobHandler.ensureCurrent()

                    if (currentGuildId == guildId && _uiState.value.showMusicStatus) {
                        loadMusicStatus(parts = parts)
                    }
                }
        }
    }

    private enum class JobKey {
        MusicStatus,
        Page,
        Command,
        CurrentUser,
        Favorites,
        Connection,
        MusicStatusEvents
    }
}
