package com.dc.melodiasmario.feature.serversettings.presentation

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.dc.melodiasmario.core.domain.botcontrol.usecase.ObserveBotCommandStatusUseCase
import com.dc.melodiasmario.core.domain.musicstatus.usecase.GetMusicStatusUseCase
import com.dc.melodiasmario.core.domain.playbackmonitor.usecase.ObserveCurrentPlaybackMonitorUseCase
import com.dc.melodiasmario.core.domain.playbackmonitor.usecase.RefreshCurrentPlaybackMonitorUseCase
import com.dc.melodiasmario.core.domain.playbackmonitor.usecase.StartCurrentPlaybackMonitorUseCase
import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveGuildRealtimeUseCase
import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveRealtimeConnectionStateUseCase
import com.dc.melodiasmario.core.domain.serversettings.usecase.GetServerSettingsUseCase
import com.dc.melodiasmario.core.domain.serversettings.usecase.UpdateServerSettingsUseCase
import com.dc.melodiasmario.core.model.playbackmonitor.CurrentPlaybackMonitorState
import com.dc.melodiasmario.core.model.realtime.ServerSettingsRealtimeEvent
import com.dc.melodiasmario.core.model.serversettings.ServerSettingsChange
import com.dc.melodiasmario.core.presentation.command.BotCommandCoordinator
import com.dc.melodiasmario.core.presentation.command.CommandLock
import com.dc.melodiasmario.core.presentation.job.PresentationJobHandler
import com.dc.melodiasmario.core.presentation.music.mapper.toMusicStatusUiState
import com.dc.melodiasmario.core.presentation.realtime.RealtimeRefreshObserver
import com.dc.melodiasmario.core.presentation.realtime.whileScreenVisible
import com.dc.melodiasmario.core.presentation.runAction
import com.dc.melodiasmario.feature.serversettings.presentation.command.ServerSettingsCommandHandler
import com.dc.melodiasmario.feature.serversettings.presentation.state.ServerSettingsUiState
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharedFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asSharedFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.conflate
import kotlinx.coroutines.flow.filterIsInstance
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
    private val observeGuildRealtimeUseCase: ObserveGuildRealtimeUseCase,
    private val observeBotCommandStatusUseCase: ObserveBotCommandStatusUseCase,
    private val observeRealtimeConnectionStateUseCase: ObserveRealtimeConnectionStateUseCase
) : ViewModel() {
    private val _uiState = MutableStateFlow(value = ServerSettingsUiState())

    /** Read-only confirmed settings and interaction state. */
    val uiState: StateFlow<ServerSettingsUiState> = _uiState.asStateFlow()

    /** Shared authoritative playback used only for the header and detailed status. */
    val playbackState: StateFlow<CurrentPlaybackMonitorState> = observeCurrentPlaybackMonitorUseCase()
    private val _effect = MutableSharedFlow<ServerSettingsEffect>()

    /** One-time navigation and terminal feedback for the route. */
    val effect: SharedFlow<ServerSettingsEffect> = _effect.asSharedFlow()
    private val events = MutableSharedFlow<ServerSettingsEvent>(extraBufferCapacity = 64)
    private var currentGuildId: String? = null
    private val presentationJobHandler = PresentationJobHandler<JobKey>(coroutineScope = viewModelScope)
    private val commandLock = CommandLock(uiState = _uiState)
    private val botCommandCoordinator = BotCommandCoordinator(
        coroutineScope = viewModelScope,
        observeGuildRealtime = observeGuildRealtimeUseCase::invoke,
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
                    if (!playbackState.value.isConnected) {
                        loadSettings()
                    }

                    _effect.emit(value = ServerSettingsEffect.Message.Saved)
                },
                onFailed = { _effect.emit(value = ServerSettingsEffect.Message.Failed) },
                onTimedOut = {
                    loadSettings()

                    _effect.emit(value = ServerSettingsEffect.Message.OutcomeUnknown)
                },
                onCompleted = { loadSettings() }
            )
        }
    )

    private val isScreenVisible = MutableStateFlow(value = false)

    private val realtimeRefreshObserver = RealtimeRefreshObserver(
        connectionState = observeRealtimeConnectionStateUseCase(),
        refreshIntervalMillis = FALLBACK_INTERVAL_MILLIS,
        refreshOnReconnect = false
    )

    init {
        collectEvents()
    }

    /** Updates whether screen-specific synchronization is allowed. */
    fun setScreenVisible(visible: Boolean) {
        isScreenVisible.value = visible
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
            botCommandCoordinator.clear()

            currentGuildId = guildId

            _uiState.value = ServerSettingsUiState()
        }

        botCommandCoordinator.start(guildId = guildId)
        startCurrentPlaybackMonitorUseCase(guildId = guildId)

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
                            settings = musicStatus.serverSettings,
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
            observeGuildRealtimeUseCase(guildId = guildId)
                .whileScreenVisible(isVisible = isScreenVisible)
                .filterIsInstance<ServerSettingsRealtimeEvent>()
                .conflate()
                .collect {
                    _uiState.first {
                        settingsState -> !settingsState.isCommandInFlight && !settingsState.isLoading
                    }

                    presentationJobHandler.ensureCurrent()

                    if (currentGuildId == guildId) {
                        loadSettings()
                    }
                }
        }
    }

    private fun observeConnection(guildId: String) {
        presentationJobHandler.launchLatest(key = JobKey.Connection) {
            realtimeRefreshObserver.observeWhileVisible(isVisible = isScreenVisible) {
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

    private companion object {
        const val FALLBACK_INTERVAL_MILLIS = 30_000L
    }
}
