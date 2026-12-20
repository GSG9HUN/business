package com.dc.melodiasmario.core.data.playbackmonitor

import kotlinx.coroutines.cancel
import kotlinx.coroutines.flow.first
import com.dc.melodiasmario.core.data.auth.AuthSessionMemoryCache
import com.dc.melodiasmario.core.common.Resource
import com.dc.melodiasmario.core.domain.currenttrack.usecase.GetCurrentTrackUseCase
import com.dc.melodiasmario.core.domain.playbackmonitor.CurrentPlaybackMonitorRepository
import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveGuildRealtimeUseCase
import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveRealtimeConnectionStateUseCase
import com.dc.melodiasmario.core.model.playbackmonitor.CurrentPlaybackMonitorState
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEventNames
import com.dc.melodiasmario.core.model.realtime.RealtimeConnectionState
import kotlin.time.Clock
import kotlin.time.Duration.Companion.milliseconds
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.CoroutineStart
import kotlinx.coroutines.Job
import kotlinx.coroutines.SupervisorJob
import kotlinx.coroutines.channels.BufferOverflow
import kotlinx.coroutines.coroutineScope
import kotlinx.coroutines.currentCoroutineContext
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.collectLatest
import kotlinx.coroutines.flow.distinctUntilChanged
import kotlinx.coroutines.flow.map
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.isActive
import kotlinx.coroutines.launch
import org.koin.core.annotation.Single
import kotlinx.coroutines.ensureActive

/**
 * Implements current playback monitor data access using the injected data sources.
 */
@Single(binds = [CurrentPlaybackMonitorRepository::class])
class CurrentPlaybackMonitorRepositoryImpl(
    private val authSessionMemoryCache: AuthSessionMemoryCache,
    private val getCurrentTrackUseCase: GetCurrentTrackUseCase,
    private val observeGuildRealtimeUseCase: ObserveGuildRealtimeUseCase,
    private val observeRealtimeConnectionStateUseCase: ObserveRealtimeConnectionStateUseCase
) : CurrentPlaybackMonitorRepository {
    private val coroutineScope = CoroutineScope(context = SupervisorJob())
    private val _playbackMonitorState = MutableStateFlow(value = CurrentPlaybackMonitorState())
    override val playbackMonitorState: StateFlow<CurrentPlaybackMonitorState> = _playbackMonitorState.asStateFlow()
    private val refreshRequests = MutableSharedFlow<Unit>(
        extraBufferCapacity = 1,
        onBufferOverflow = BufferOverflow.DROP_OLDEST
    )
    private var owner: Long? = null
    private var monitorJob: Job? = null
    private var currentGuildId: String? = null

    private fun requestRefresh() {
        refreshRequests.tryEmit(Unit)
    }

    override fun start(guildId: String) {
        val account = authSessionMemoryCache.generation.value

        if (owner == account && currentGuildId == guildId && monitorJob?.isActive == true) {
            return
        }

        monitorJob?.cancel()
        owner = account
        currentGuildId = guildId

        _playbackMonitorState.value = CurrentPlaybackMonitorState(guildId = guildId, isRefreshing = true)

        monitorJob = coroutineScope.launch {
            val monitor = this

            launch {
                authSessionMemoryCache.generation.first { it != account }
                if (owner == account && currentGuildId == guildId) {
                    _playbackMonitorState.value = CurrentPlaybackMonitorState()
                }
                monitor.cancel()
            }

            _playbackMonitorState.subscriptionCount.map { subscriberCount -> subscriberCount > 0 }
                .distinctUntilChanged()
                .collectLatest { hasSubscribers ->
                    if (hasSubscribers) {
                        observeActiveGuild(guildId = guildId)
                    }
                }
        }
    }

    private suspend fun observeActiveGuild(guildId: String) {
        coroutineScope {
            launch(start = CoroutineStart.UNDISPATCHED) {
                observeRefreshRequests(guildId = guildId)
            }
            launch { observeRealtime(guildId = guildId) }
            launch { observeConnection() }
            requestRefresh()
        }
    }

    private suspend fun observeRefreshRequests(guildId: String) {
        refreshRequests.collect {
            refreshInternal(guildId = guildId)
        }
    }

    override fun refresh() {
        requestRefresh()
    }

    private suspend fun observeRealtime(guildId: String) {
        observeGuildRealtimeUseCase(guildId = guildId)
            .collect { event ->
                if (event.eventName.shouldRefreshPlayback()) {
                    requestRefresh()
                }
            }
    }

    private suspend fun observeConnection() {
        observeRealtimeConnectionStateUseCase()
            .map { connectionState ->
                connectionState == RealtimeConnectionState.Connected
            }
            .distinctUntilChanged()
            .collectLatest { isConnected ->

                _playbackMonitorState.update { state ->
                    state.copy(isConnected = isConnected)
                }

                isConnected.takeIf { it }?.let {
                    requestRefresh()
                } ?: pollFallback()
            }
    }

    private suspend fun pollFallback() {

        while (currentCoroutineContext().isActive) {
            delay(duration = REFRESH_INTERVAL_MILLIS.milliseconds)
            requestRefresh()
        }
    }

    private suspend fun refreshInternal(guildId: String) {
        getCurrentTrackUseCase(guildId = guildId)
            .collect { result ->

                currentCoroutineContext().ensureActive()

                if (currentGuildId != guildId) {
                    return@collect
                }

                when (result) {
                    Resource.Loading -> _playbackMonitorState.update { currentPlaybackMonitorState ->
                        currentPlaybackMonitorState.copy(
                            isRefreshing = true
                        )
                    }

                    is Resource.Success -> _playbackMonitorState.update { currentPlaybackMonitorState ->
                        currentPlaybackMonitorState.copy(
                            guildId = guildId,
                            currentTrack = result.data,
                            isRefreshing = false,
                            lastUpdatedAtMillis = Clock.System.now()
                                .toEpochMilliseconds(),
                            errorMessage = null
                        )
                    }

                    is Resource.Error -> _playbackMonitorState.update { currentPlaybackMonitorState ->
                        currentPlaybackMonitorState.copy(
                            isRefreshing = false,
                            errorMessage = result.error.message
                        )
                    }
                }
            }
    }

    private fun String.shouldRefreshPlayback(): Boolean {
        return this in setOf(
            MobileRealtimeEventNames.PlaybackSnapshotChanged,
            MobileRealtimeEventNames.CurrentTrackChanged,
            MobileRealtimeEventNames.PlaybackStarted,
            MobileRealtimeEventNames.PlaybackPaused,
            MobileRealtimeEventNames.PlaybackResumed,
            MobileRealtimeEventNames.PlaybackStopped,
            MobileRealtimeEventNames.PlaybackSkipped,
            MobileRealtimeEventNames.PlaybackPreviousStarted,
            MobileRealtimeEventNames.RepeatModeChanged,
            MobileRealtimeEventNames.PlaybackPositionChanged,
            MobileRealtimeEventNames.PlaybackLoadFailed,
            MobileRealtimeEventNames.QueueSnapshotChanged,
            MobileRealtimeEventNames.QueueItemAdded,
            MobileRealtimeEventNames.QueueItemsAdded,
            MobileRealtimeEventNames.QueueItemRemoved,
            MobileRealtimeEventNames.QueueCleared,
            MobileRealtimeEventNames.QueueShuffled,
            MobileRealtimeEventNames.QueueItemMoved,
            MobileRealtimeEventNames.QueueItemClaimed,
            MobileRealtimeEventNames.QueueCompacted,
            MobileRealtimeEventNames.RepeatListSnapshotChanged,
            MobileRealtimeEventNames.GuildBotStatusChanged,
            MobileRealtimeEventNames.BotJoinedVoiceChannel,
            MobileRealtimeEventNames.BotLeftVoiceChannel,
            MobileRealtimeEventNames.BotVoiceUserCountChanged
        )
    }

    private companion object {
        const val REFRESH_INTERVAL_MILLIS = 15_000L
    }
}
