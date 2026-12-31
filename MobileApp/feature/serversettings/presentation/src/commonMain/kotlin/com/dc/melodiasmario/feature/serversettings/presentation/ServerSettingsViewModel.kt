package com.dc.melodiasmario.feature.serversettings.presentation

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.dc.melodiasmario.core.domain.botcontrol.usecase.ObserveBotCommandStatusUseCase
import com.dc.melodiasmario.core.domain.musicstatus.usecase.GetMusicStatusUseCase
import com.dc.melodiasmario.core.domain.playbackmonitor.usecase.ObserveCurrentPlaybackMonitorUseCase
import com.dc.melodiasmario.core.domain.playbackmonitor.usecase.RefreshCurrentPlaybackMonitorUseCase
import com.dc.melodiasmario.core.domain.playbackmonitor.usecase.StartCurrentPlaybackMonitorUseCase
import com.dc.melodiasmario.core.domain.serversettings.usecase.GetServerSettingsUseCase
import com.dc.melodiasmario.core.domain.serversettings.usecase.UpdateServerSettingsUseCase
import com.dc.melodiasmario.core.model.playbackmonitor.CurrentPlaybackMonitorState
import com.dc.melodiasmario.core.model.serversettings.ServerSettingsChange
import com.dc.melodiasmario.core.presentation.feedback.FeedbackOperation
import com.dc.melodiasmario.core.presentation.command.BotCommandCoordinator
import com.dc.melodiasmario.core.presentation.command.CommandLock
import com.dc.melodiasmario.core.presentation.feedback.emitSuccess
import com.dc.melodiasmario.core.presentation.job.PresentationJobHandler
import com.dc.melodiasmario.core.presentation.music.mapper.toMusicStatusUiState
import com.dc.melodiasmario.core.presentation.playbackmonitor.PlaybackMonitorObserver
import com.dc.melodiasmario.core.presentation.runAction
import com.dc.melodiasmario.core.realtime.screen.CommandRealtime
import com.dc.melodiasmario.core.realtime.screen.ServerSettingsRealtime
import com.dc.melodiasmario.feature.serversettings.presentation.command.ServerSettingsCommandHandler
import com.dc.melodiasmario.feature.serversettings.presentation.state.ServerSettingsUiState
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

/** Coordinates serialized settings events, confirmed state and durable command completion using player conventions. */
@KoinViewModel
class ServerSettingsViewModel(
    private val getMusicStatusUseCase: GetMusicStatusUseCase,
    private val getServerSettingsUseCase: GetServerSettingsUseCase,
    private val updateServerSettingsUseCase: UpdateServerSettingsUseCase,
    private val observeCurrentPlaybackMonitorUseCase: ObserveCurrentPlaybackMonitorUseCase,
    private val startCurrentPlaybackMonitorUseCase: StartCurrentPlaybackMonitorUseCase,
    private val refreshCurrentPlaybackMonitorUseCase: RefreshCurrentPlaybackMonitorUseCase,
    private val commandRealtime: CommandRealtime,
    private val observeBotCommandStatusUseCase: ObserveBotCommandStatusUseCase,
    private val realtime: ServerSettingsRealtime
) : ViewModel() {
    private val _uiState = MutableStateFlow(value = ServerSettingsUiState())

    /** Read-only confirmed settings and interaction state. */
    val uiState: StateFlow<ServerSettingsUiState> = _uiState.asStateFlow()

    private val playbackMonitorObserver = PlaybackMonitorObserver(
        coroutineScope = viewModelScope,
        observePlayback = observeCurrentPlaybackMonitorUseCase::invoke,
        onPlayback = ::updatePlayback
    )
    private val _effect = MutableSharedFlow<ServerSettingsEffect>()

    /** One-time navigation and terminal feedback for the route. */
    val effect: SharedFlow<ServerSettingsEffect> = _effect.asSharedFlow()
    private val events = MutableSharedFlow<ServerSettingsEvent>(extraBufferCapacity = 64)
    private var currentGuildId: String? = null
    private val presentationJobHandler = PresentationJobHandler<JobKey>(coroutineScope = viewModelScope)
    private val commandLock = CommandLock(uiState = _uiState)
    private val botCommandCoordinator = BotCommandCoordinator(
        coroutineScope = viewModelScope,
        observeCommands = commandRealtime::events,
        observeCommandStatus = observeBotCommandStatusUseCase::invoke
    )
    private val serverSettingsCommandHandler = ServerSettingsCommandHandler(
        updateServerSettingsUseCase = updateServerSettingsUseCase,
        uiState = _uiState,
        effects = _effect,
        currentGuildIdProvider = { currentGuildId },
        ensureCommandActive = { presentationJobHandler.ensureCurrent() },
        onTrackPendingCommand = { command ->
            botCommandCoordinator.handleCompletion(
                command = command,
                onSucceeded = {
                    if (!_uiState.value.isConnected) {
                        loadSettings()
                    }

                    _effect.emitSuccess(value = ServerSettingsEffect.Message.Saved, operation = FeedbackOperation.Settings)
                },
                onFailed = { _effect.emit(value = ServerSettingsEffect.Message.Failed) },
                onTimedOut = {
                    loadSettings()

                    _effect.emit(value = ServerSettingsEffect.Message.OutcomeUnknown)
                }
            )
        }
    )

    private val isScreenVisible = MutableStateFlow(value = false)

    init {
        collectEvents()
    }

    /** Updates whether screen-specific synchronization is allowed. */
    fun setScreenVisible(visible: Boolean) {
        isScreenVisible.value = visible

        if (visible && currentGuildId != null) {
            playbackMonitorObserver.start()
        } else {
            playbackMonitorObserver.stop()
        }
    }

    private fun updatePlayback(playbackState: CurrentPlaybackMonitorState) {
        val matchesGuild = playbackState.guildId == currentGuildId
        val isConnected = matchesGuild && playbackState.isConnected
        val isPlaybackLive = isConnected && playbackState.errorMessage == null && playbackState.lastUpdatedAtMillis > 0L

        _uiState.update { settingsState ->
            settingsState.copy(
                currentTrack = playbackState.currentTrack?.takeIf { playback -> matchesGuild && playback.guildId == currentGuildId },
                isConnected = isConnected,
                isPlaybackLive = isPlaybackLive
            )
        }
    }

    /** Submits UI intentions through the shared serialized event pattern. */
    fun onEvent(event: ServerSettingsEvent) {
        viewModelScope.launch {
            events.emit(value = event)
        }
    }

    private fun collectEvents() {
        viewModelScope.launch {
            events.collect { event -> handleEvent(event = event) }
        }
    }

    private suspend fun handleEvent(event: ServerSettingsEvent) {
        when (event) {
            is ServerSettingsEvent.LoadServerSettings -> loadServerSettings(guildId = event.guildId)
            ServerSettingsEvent.Refresh -> {
                if (_uiState.value.showStatus) {
                    loadMusicStatus()
                }

                if (!_uiState.value.isCommandInFlight) {
                    refreshCurrentPlaybackMonitorUseCase()
                    loadSettings()
                }
            }

            is ServerSettingsEvent.Change -> changeSettings(change = event.change)
            ServerSettingsEvent.SelectRole -> {
                if (_uiState.value.canEdit) {
                    _uiState.update { currentUiState -> currentUiState.copy(showRolePicker = true) }
                }
            }

            ServerSettingsEvent.ShowStatus -> {
                _uiState.update { currentUiState -> currentUiState.copy(showStatus = true) }
                loadMusicStatus()
            }

            ServerSettingsEvent.DismissDialog -> _uiState.update { currentUiState ->
                currentUiState.copy(showRolePicker = false, showStatus = false)
            }

            ServerSettingsEvent.BackClicked -> _effect.emit(value = ServerSettingsEffect.Navigation.Back)
        }
    }

    private fun loadServerSettings(guildId: String) {
        if (currentGuildId != guildId) {
            presentationJobHandler.cancelAll()
            playbackMonitorObserver.stop()
            botCommandCoordinator.clear()

            currentGuildId = guildId

            _uiState.value = ServerSettingsUiState()
        }

        botCommandCoordinator.start(guildId = guildId)
        startCurrentPlaybackMonitorUseCase(guildId = guildId)

        if (isScreenVisible.value) {
            playbackMonitorObserver.start()
        }

        observeSettingsChanges(guildId = guildId)
        observeConnection(guildId = guildId)

        loadSettings()
    }

    private fun loadSettings() {
        val guildId = currentGuildId ?: return
        presentationJobHandler.launchLatest(key = JobKey.Read) {
            getServerSettingsUseCase(guildId = guildId).onEach {
                presentationJobHandler.ensureCurrent()
            }
                .runAction(
                    uiState = _uiState,
                    effects = _effect,
                    onLoading = { currentUiState -> currentUiState.copy(isLoading = true, hasError = false) },
                    onSuccessWithData = { currentUiState, settings ->
                        currentUiState.copy(settings = settings, isLoading = false, hasError = false)
                    },
                    onError = { currentUiState, _ -> currentUiState.copy(isLoading = false, hasError = true) }
                )
        }
    }

    private fun changeSettings(change: ServerSettingsChange) {
        if (!_uiState.value.canEdit || !commandLock.startIfIdle()) {
            return
        }

        presentationJobHandler.cancel(key = JobKey.Read)
        _uiState.update { currentUiState -> currentUiState.copy(showRolePicker = false) }
        presentationJobHandler.launchLatest(key = JobKey.Command) {
            try {
                serverSettingsCommandHandler.handle(change = change)
            } finally {
                if (presentationJobHandler.isCurrent()) {
                    commandLock.finish()
                }
            }
        }
    }

    override fun onCleared() {
        presentationJobHandler.cancelAll()
        playbackMonitorObserver.stop()
        botCommandCoordinator.clear()
        super.onCleared()
    }

    private fun loadMusicStatus() {
        val selectedGuildId = currentGuildId ?: return
        presentationJobHandler.launchLatest(key = JobKey.MusicStatus) {
            getMusicStatusUseCase(guildId = selectedGuildId).onEach {
                presentationJobHandler.ensureCurrent()
            }
                .runAction(
                    uiState = _uiState,
                    effects = _effect,
                    onLoading = { currentUiState ->
                        currentUiState.copy(
                            musicStatus = null,
                            isMusicStatusLoading = true
                        )
                    },
                    onSuccessWithData = { currentUiState, musicStatus ->
                        currentUiState.copy(
                            musicStatus = musicStatus.toMusicStatusUiState(),
                            isMusicStatusLoading = false
                        )
                    },
                    onError = { currentUiState, _ ->
                        currentUiState.copy(
                            musicStatus = null,
                            isMusicStatusLoading = false
                        )
                    }
                )
        }
    }

    private fun observeSettingsChanges(guildId: String) {
        presentationJobHandler.launchLatest(key = JobKey.Realtime) {
            realtime.changes(guildId = guildId, isVisible = isScreenVisible) {
                _uiState.first { state -> !state.isCommandInFlight && !state.isLoading }
            }.collect {
                presentationJobHandler.ensureCurrent()

                if (currentGuildId == guildId) {
                    loadSettings()
                }
            }
        }
    }

    private fun observeConnection(guildId: String) {
        presentationJobHandler.launchLatest(key = JobKey.Connection) {
            realtime.fallback.observeWhileVisible(isVisible = isScreenVisible) {
                _uiState.first { settingsState -> !settingsState.isLoading && !settingsState.isCommandInFlight }

                if (currentGuildId == guildId) {
                    loadSettings()
                }
            }
        }
    }

    private enum class JobKey {
        MusicStatus,
        Read,
        Command,
        Realtime,
        Connection
    }
}
