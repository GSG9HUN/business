package com.dc.melodiasmario.feature.audioeffect.presentation

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.dc.melodiasmario.core.domain.audioeffect.usecase.ApplyAudioEffectsUseCase
import com.dc.melodiasmario.core.domain.audioeffect.usecase.GetAudioEffectsUseCase
import com.dc.melodiasmario.core.domain.audioeffect.usecase.SaveAudioEffectPresetUseCase
import com.dc.melodiasmario.core.domain.botcontrol.usecase.ObserveBotCommandStatusUseCase
import com.dc.melodiasmario.core.domain.currenttrack.usecase.PauseUseCase
import com.dc.melodiasmario.core.domain.currenttrack.usecase.PlayUseCase
import com.dc.melodiasmario.core.domain.currentuser.usecase.GetCurrentUserUseCase
import com.dc.melodiasmario.core.domain.musicstatus.usecase.GetMusicStatusUseCase
import com.dc.melodiasmario.core.domain.playbackmonitor.usecase.ObserveCurrentPlaybackMonitorUseCase
import com.dc.melodiasmario.core.domain.playbackmonitor.usecase.RefreshCurrentPlaybackMonitorUseCase
import com.dc.melodiasmario.core.domain.playbackmonitor.usecase.StartCurrentPlaybackMonitorUseCase
import com.dc.melodiasmario.core.model.audioeffect.AudioEffectsSettings
import com.dc.melodiasmario.core.model.audioeffect.EqualizerScale
import com.dc.melodiasmario.core.model.audioeffect.curve.createBassEqualizerCurve
import com.dc.melodiasmario.core.model.playbackmonitor.CurrentPlaybackMonitorState
import com.dc.melodiasmario.core.model.playbackmonitor.RefreshTarget
import com.dc.melodiasmario.core.presentation.command.BotCommandCoordinator
import com.dc.melodiasmario.core.presentation.command.CommandLock
import com.dc.melodiasmario.core.presentation.job.PresentationJobHandler
import com.dc.melodiasmario.core.presentation.playbackmonitor.PlaybackMonitorObserver
import com.dc.melodiasmario.core.realtime.screen.AudioEffectsRealtime
import com.dc.melodiasmario.core.realtime.screen.CommandRealtime
import com.dc.melodiasmario.feature.audioeffect.presentation.command.AudioEffectsCommandHandler
import com.dc.melodiasmario.feature.audioeffect.presentation.command.AudioEffectsReadHandler
import com.dc.melodiasmario.feature.audioeffect.presentation.model.AudioEffectsJobKey
import com.dc.melodiasmario.feature.audioeffect.presentation.model.AudioEffectsTab
import com.dc.melodiasmario.feature.audioeffect.presentation.model.DraftUpdate
import com.dc.melodiasmario.feature.audioeffect.presentation.observer.AudioEffectsSnapshotObserver
import com.dc.melodiasmario.feature.audioeffect.presentation.state.AudioEffectsUiState
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharedFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asSharedFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch
import org.koin.core.annotation.KoinViewModel

/** Owns guild-scoped drafts and waits for durable command completion before reading back sound settings. */
@KoinViewModel
class AudioEffectsViewModel(
    private val getMusicStatusUseCase: GetMusicStatusUseCase,
    private val getAudioEffectsUseCase: GetAudioEffectsUseCase,
    private val applyAudioEffectsUseCase: ApplyAudioEffectsUseCase,
    private val saveAudioEffectPresetUseCase: SaveAudioEffectPresetUseCase,
    private val getCurrentUserUseCase: GetCurrentUserUseCase,
    private val realtime: AudioEffectsRealtime,
    private val startCurrentPlaybackMonitorUseCase: StartCurrentPlaybackMonitorUseCase,
    private val observeCurrentPlaybackMonitorUseCase: ObserveCurrentPlaybackMonitorUseCase,
    private val refreshCurrentPlaybackMonitorUseCase: RefreshCurrentPlaybackMonitorUseCase,
    private val playUseCase: PlayUseCase,
    private val pauseUseCase: PauseUseCase,
    private val commandRealtime: CommandRealtime,
    private val observeBotCommandStatusUseCase: ObserveBotCommandStatusUseCase
) : ViewModel() {
    private val _uiState = MutableStateFlow(value = AudioEffectsUiState())

    private var visibleGuildId: String? = null
    private var hasObservedEditor = false
    /** Read-only settings and interaction state. */
    val uiState: StateFlow<AudioEffectsUiState> = _uiState.asStateFlow()
    private val _effect = MutableSharedFlow<AudioEffectsEffect>()

    /** Terminal outcome notifications consumed by the route. */
    val effect: SharedFlow<AudioEffectsEffect> = _effect.asSharedFlow()
    private val events = MutableSharedFlow<AudioEffectsEvent>(extraBufferCapacity = 64)

    private var guildId: String? = null
    private var currentUserId: String? = null
    private val presentationJobHandler = PresentationJobHandler<AudioEffectsJobKey>(coroutineScope = viewModelScope)
    private val commandLock = CommandLock(uiState = _uiState)
    private val playbackMonitorObserver = PlaybackMonitorObserver(
        coroutineScope = viewModelScope,
        observePlayback = observeCurrentPlaybackMonitorUseCase::invoke,
        onPlayback = ::updatePlayback
    )
    private val botCommandCoordinator = BotCommandCoordinator(
        coroutineScope = viewModelScope,
        observeCommands = commandRealtime::events,
        currentUserIdProvider = { currentUserId },
        observeCommandStatus = observeBotCommandStatusUseCase::invoke
    )


    private val audioEffectsReadHandler = AudioEffectsReadHandler(
        getAudioEffectsUseCase = getAudioEffectsUseCase,
        getCurrentUserUseCase = getCurrentUserUseCase,
        getMusicStatusUseCase = getMusicStatusUseCase,
        uiState = _uiState,
        effects = _effect,
        currentGuildIdProvider = { guildId },
        ensureActive = { presentationJobHandler.ensureCurrent() },
        onCurrentUserLoaded = { userId -> currentUserId = userId }
    )
    private val audioEffectsCommandHandler = AudioEffectsCommandHandler(
        applyAudioEffectsUseCase = applyAudioEffectsUseCase,
        saveAudioEffectPresetUseCase = saveAudioEffectPresetUseCase,
        playUseCase = playUseCase,
        pauseUseCase = pauseUseCase,
        uiState = _uiState,
        effects = _effect,
        currentGuildIdProvider = { guildId },
        ensureActive = { presentationJobHandler.ensureCurrent() },
        refreshSnapshot = { draftUpdate -> audioEffectsReadHandler.refreshSnapshot(draftUpdate = draftUpdate, forceRefresh = true) },
        refreshPlayback = {
            val monitor = observeCurrentPlaybackMonitorUseCase().value

            if (monitor.guildId == guildId && !monitor.isConnected) {
                refreshCurrentPlaybackMonitorUseCase(targets = setOf(RefreshTarget.Playback))
            }
        },
        onTrackPendingCommand = { command, invalidatesSoundOnTimeout, onSucceeded ->
            botCommandCoordinator.handleCompletion(
                command = command,
                onSucceeded = onSucceeded,
                onCompleted = { presentationJobHandler.ensureCurrent() },
                onFailed = {
                    _uiState.update { currentUiState -> currentUiState.copy(loadFailed = true) }
                    _effect.emit(value = AudioEffectsEffect.Message.Failed)
                },
                onTimedOut = {

                    if (invalidatesSoundOnTimeout) {
                        _uiState.update { currentUiState -> currentUiState.copy(synchronized = false, loadFailed = true) }
                    }

                    _effect.emit(value = AudioEffectsEffect.Message.TimedOut)
                }
            )
        }
    )
    private val audioEffectsSnapshotObserver =
        AudioEffectsSnapshotObserver(
            presentationJobHandler = presentationJobHandler,
            uiState = uiState,
            realtime = realtime,
            markChange = audioEffectsReadHandler::markChange,
            refreshIfNeeded = audioEffectsReadHandler::refreshIfNeeded
        )

    init {
        collectEvents()
    }

    /** Keeps background reads scoped to the visible editor and preserves pending commands. */
    fun setScreenVisible(guildId: String, visible: Boolean) {
        if (visible && visibleGuildId != guildId) {
            visibleGuildId = guildId
            startVisibleObservers(guildId = guildId)
        } else if (!visible && visibleGuildId == guildId) {
            visibleGuildId = null
            audioEffectsSnapshotObserver.stop()
            playbackMonitorObserver.stop()
        }
    }

    private fun startVisibleObservers(guildId: String) {
        if (this.guildId != guildId || visibleGuildId != guildId) {
            return
        }

        playbackMonitorObserver.start()

        audioEffectsSnapshotObserver.start(guildId = guildId, catchUp = hasObservedEditor)

        hasObservedEditor = true
    }
    private fun collectEvents() {
        viewModelScope.launch {
            events.collect { event -> handleEvent(event = event) }
        }
    }

    private fun loadAudioEffects(guildId: String) {
        if (this.guildId == guildId) {
            return
        }

        clearSession()
        this.guildId = guildId
        _uiState.value = AudioEffectsUiState()
        botCommandCoordinator.start(guildId = guildId)
        startCurrentPlaybackMonitorUseCase(guildId = guildId)
        presentationJobHandler.launchLatest(key = AudioEffectsJobKey.Read) {
            try {
                audioEffectsReadHandler.loadCurrentUser()
                val refreshed = audioEffectsReadHandler.refreshSnapshot(draftUpdate = DraftUpdate.ReplaceAll)

                presentationJobHandler.ensureCurrent()
                _uiState.update { currentUiState -> currentUiState.copy(synchronized = refreshed) }
            } finally {
                if (presentationJobHandler.isCurrent()) {
                    _uiState.update { currentUiState -> currentUiState.copy(isLoading = false) }
                }
            }
        }
        startVisibleObservers(guildId = guildId)
    }

    private fun clearSession() {
        hasObservedEditor = false
        presentationJobHandler.cancelAll()
        audioEffectsReadHandler.invalidateSnapshot()
        playbackMonitorObserver.stop()
        commandLock.finish()
        _uiState.update { currentUiState -> currentUiState.copy(isLoading = false) }
        botCommandCoordinator.clear()
        guildId = null
        currentUserId = null
    }

    /** Queues UI intentions through the same serialized event pipeline as the other feature view models. */
    fun onEvent(event: AudioEffectsEvent) {
        viewModelScope.launch {
            events.emit(value = event)
        }
    }

    private suspend fun handleEvent(event: AudioEffectsEvent) {
        when (event) {
            AudioEffectsEvent.MusicStatusClicked -> {
                _uiState.update { currentUiState -> currentUiState.copy(showMusicStatus = true) }
                loadMusicStatus()
            }

            AudioEffectsEvent.MusicStatusDismissed -> _uiState.update { currentUiState ->
                currentUiState.copy(showMusicStatus = false)
            }

            AudioEffectsEvent.ServerSettingsClicked -> _effect.emit(value = AudioEffectsEffect.Navigation.ServerSettings)
            is AudioEffectsEvent.LoadAudioEffects -> loadAudioEffects(guildId = event.guildId)
            AudioEffectsEvent.BackClicked, AudioEffectsEvent.PlayerClicked -> navigateBack(event = event)
            is AudioEffectsEvent.TabSelected -> _uiState.update { currentState ->
                currentState.copy(tab = event.tab)
            }

            AudioEffectsEvent.Refresh -> {
                if (_uiState.value.showMusicStatus) {
                    loadMusicStatus()
                }

                refreshCurrentPlaybackMonitorUseCase()
                refreshSettings()
            }
            AudioEffectsEvent.PlayPauseClicked -> executeCommand(event = event)
            else -> {
                if (_uiState.value.canEdit) {
                    handleEditorEvent(event = event)
                }
            }
        }
    }

    private suspend fun navigateBack(event: AudioEffectsEvent) {
        when {
            event == AudioEffectsEvent.BackClicked && _uiState.value.tab != AudioEffectsTab.Basic -> {
                _uiState.update { currentState -> currentState.copy(tab = AudioEffectsTab.Basic) }
            }

            else -> {
                clearSession()
                _effect.emit(value = AudioEffectsEffect.Navigation.Back)
            }
        }
    }

    private fun handleEditorEvent(event: AudioEffectsEvent) {
        when (event) {
            is AudioEffectsEvent.SpeedChanged -> edit { settings ->
                settings.copy(speed = event.value.coerceIn(minimumValue = .5f, maximumValue = 2f))
            }

            is AudioEffectsEvent.PitchChanged -> edit { settings ->
                settings.copy(pitch = event.value.coerceIn(minimumValue = .5f, maximumValue = 2f))
            }

            is AudioEffectsEvent.BassChanged -> edit { settings ->
                settings.copy(equalizer = createBassEqualizerCurve(decibels = event.decibels))
            }

            is AudioEffectsEvent.EqualizerBandSelected -> _uiState.update { state ->
                when (event.index) {
                    in state.draft.equalizer.indices -> state.copy(selectedBand = event.index)
                    else -> state
                }
            }

            is AudioEffectsEvent.EqualizerChanged -> editBand(index = event.index) { event.decibels }

            is AudioEffectsEvent.EqualizerStepped -> editBand(index = event.index) { current ->
               when{
                   event.increase -> current + EqualizerScale.STEP_DB
                   else -> current - EqualizerScale.STEP_DB
               }
            }

            AudioEffectsEvent.DiscardEqualizer -> _uiState.update { state ->
                val gains = state.snapshot?.settings?.equalizer ?: return@update state
                state.copy(draft = state.draft.copy(equalizer = gains))
            }

            is AudioEffectsEvent.EffectToggled -> edit { settings ->
                settings.copy(
                    effects = if (event.enabled) {
                        settings.effects + (event.control.filterName to event.control.defaults)
                    } else {
                        settings.effects - event.control.filterName
                    }
                )
            }

            is AudioEffectsEvent.EffectChanged -> edit { settings ->
                val values = settings.effects[event.control.filterName] ?: event.control.defaults
                settings.copy(effects = settings.effects + (event.control.filterName to values.mapIndexed { index, value ->
                    when (index) {
                        event.control.primaryIndex -> event.value
                        else -> value
                    }
                }))
            }

            AudioEffectsEvent.ResetEqualizer -> edit { settings -> settings.copy(equalizer = EqualizerScale.flat()) }
            AudioEffectsEvent.ApplyEqualizer,
            AudioEffectsEvent.Apply,
            AudioEffectsEvent.Reset,
            is AudioEffectsEvent.ProfileSelected,
            is AudioEffectsEvent.CustomPresetSelected,
            is AudioEffectsEvent.SavePreset,
            is AudioEffectsEvent.DeletePreset -> executeCommand(event = event)

            is AudioEffectsEvent.PageSelected -> refreshSettings(page = event.page)

            else -> {}
        }
    }

    private fun refreshSettings(page: Int = _uiState.value.snapshot?.page ?: 1) {
        if (guildId == null || _uiState.value.isLoading || _uiState.value.isCommandInFlight) {
            return
        }

        _uiState.update { currentUiState -> currentUiState.copy(isLoading = true, loadFailed = false) }
        presentationJobHandler.launchLatest(key = AudioEffectsJobKey.Read) {
            try {
                val refreshed = audioEffectsReadHandler.refreshSnapshot(draftUpdate = DraftUpdate.PreserveEdits, page = page)

                presentationJobHandler.ensureCurrent()
                _uiState.update { currentUiState -> currentUiState.copy(synchronized = refreshed) }
            } finally {
                if (presentationJobHandler.isCurrent()) {
                    _uiState.update { currentUiState -> currentUiState.copy(isLoading = false) }
                }
            }
        }
    }

    private fun updatePlayback(playbackMonitorState: CurrentPlaybackMonitorState) {
        if (guildId != null && playbackMonitorState.guildId == guildId) {
            _uiState.update { currentState ->
                currentState.copy(
                    currentTrack = playbackMonitorState.currentTrack,
                    isConnected = playbackMonitorState.isConnected
                )
            }
        }
    }

    private fun editBand(index: Int, transform: (gain: Float) -> Float) {
        edit { settings ->
            val current = settings.equalizer.getOrNull(index = index) ?: return@edit settings
            val requested = transform(current)

            if (!requested.isFinite()) {
                return@edit settings
            }

            val value = EqualizerScale.snap(decibels = requested.toDouble())
            if (value == current) {
                return@edit settings
            }

            settings.copy(equalizer = settings.equalizer.mapIndexed { band, gain -> if (index == band) value else gain })
        }
    }

    private fun edit(transform: (settings: AudioEffectsSettings) -> AudioEffectsSettings) {
        _uiState.update { currentUiState -> currentUiState.copy(draft = transform(currentUiState.draft)) }
    }

    private fun executeCommand(event: AudioEffectsEvent) {
        if (guildId == null
            || _uiState.value.isLoading
            || (event == AudioEffectsEvent.PlayPauseClicked && !_uiState.value.isConnected)
            || !commandLock.startIfIdle()) {
            return
        }

        audioEffectsReadHandler.invalidateSnapshot()
        _uiState.update { currentUiState -> currentUiState.copy(loadFailed = false) }
        presentationJobHandler.launchLatest(key = AudioEffectsJobKey.Command) {
            try {
                audioEffectsCommandHandler.handle(event = event)
            } finally {

                if (presentationJobHandler.isCurrent()) {
                    commandLock.finish()
                }
            }
        }
    }

    override fun onCleared() {
        clearSession()
        super.onCleared()
    }

    private fun loadMusicStatus() {
        presentationJobHandler.launchLatest(key = AudioEffectsJobKey.MusicStatus) {
            audioEffectsReadHandler.loadMusicStatus()
        }
    }
}
