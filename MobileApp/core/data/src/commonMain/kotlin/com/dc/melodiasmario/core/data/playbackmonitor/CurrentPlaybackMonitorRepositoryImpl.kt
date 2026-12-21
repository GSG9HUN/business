package com.dc.melodiasmario.core.data.playbackmonitor

import com.dc.melodiasmario.core.common.Resource
import com.dc.melodiasmario.core.data.auth.AuthSessionMemoryCache
import com.dc.melodiasmario.core.domain.currenttrack.usecase.GetCurrentTrackUseCase
import com.dc.melodiasmario.core.domain.playbackmonitor.CurrentPlaybackMonitorRepository
import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveGuildRealtimeUseCase
import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveRealtimeConnectionStateUseCase
import com.dc.melodiasmario.core.model.currenttrack.CurrentTrack
import com.dc.melodiasmario.core.model.playbackmonitor.CurrentPlaybackMonitorState
import com.dc.melodiasmario.core.model.playbackmonitor.RefreshTarget
import com.dc.melodiasmario.core.model.realtime.RealtimeConnectionState
import kotlin.time.Clock
import kotlin.time.Duration.Companion.milliseconds
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.CoroutineStart
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.Job
import kotlinx.coroutines.SupervisorJob
import kotlinx.coroutines.cancel
import kotlinx.coroutines.coroutineScope
import kotlinx.coroutines.currentCoroutineContext
import kotlinx.coroutines.delay
import kotlinx.coroutines.ensureActive
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.collectLatest
import kotlinx.coroutines.flow.distinctUntilChanged
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.flow.flowOn
import kotlinx.coroutines.flow.map
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.isActive
import kotlinx.coroutines.launch
import org.koin.core.annotation.Single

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
    private val coroutineScope = CoroutineScope(context = SupervisorJob() + Dispatchers.Main.immediate)
    private val _playbackMonitorState = MutableStateFlow(value = CurrentPlaybackMonitorState())
    override val playbackMonitorState: StateFlow<CurrentPlaybackMonitorState> = _playbackMonitorState.asStateFlow()
    private var requests: PendingRefreshes? = null
    private var owner: Long? = null
    private var monitorJob: Job? = null
    private var currentGuildId: String? = null

    override fun start(guildId: String) {
        val account = authSessionMemoryCache.generation.value

        coroutineScope.launch {
            if (account == authSessionMemoryCache.generation.value) {
                startMonitor(guildId = guildId, account = account)
            }
        }
    }

    private fun startMonitor(guildId: String, account: Long) {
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
                authSessionMemoryCache.generation.first { generation -> generation != account }

                if (owner == account && currentGuildId == guildId) {
                    _playbackMonitorState.value = CurrentPlaybackMonitorState()
                }
                monitor.cancel()
            }

            _playbackMonitorState.subscriptionCount.map { subscriberCount -> subscriberCount > 0 }
                .distinctUntilChanged()
                .collectLatest { hasSubscribers ->
                    if (hasSubscribers) {
                        observeActiveGuild(guildId = guildId, account = account)
                    }
                }
        }
    }

    private suspend fun observeActiveGuild(guildId: String, account: Long) {
        coroutineScope {
            val pending = PendingRefreshes()
            var snapshots = PlaybackSnapshots()
            requests = pending

            launch(start = CoroutineStart.UNDISPATCHED) {
                while (isActive) {
                    val targets = pending.take()
                    val checkpoint = snapshots

                    getCurrentTrackUseCase(guildId = guildId, targets = targets, base = _playbackMonitorState.value.currentTrack)
                        .flowOn(context = Dispatchers.Default)
                        .collect { result ->
                            currentCoroutineContext().ensureActive()

                            if (isCurrent(guildId = guildId, account = account)) {
                                applyRead(result = result, snapshots = snapshots, checkpoint = checkpoint)
                            }
                        }
                }
            }

            launch {
                observeGuildRealtimeUseCase(guildId = guildId)
                    .collect { event ->
                        currentCoroutineContext().ensureActive()

                        if (event.guildId != guildId || !isCurrent(guildId = guildId, account = account)) {
                            return@collect
                        }

                        val previous = snapshots

                        snapshots = previous.accept(event = event)

                        if (snapshots !== previous) {
                            applySnapshots(guildId = guildId, snapshots = snapshots, previous = previous)
                        }
                    }
            }

            observeConnection()
        }
    }

    override fun refresh(targets: Set<RefreshTarget>) {
        val account = authSessionMemoryCache.generation.value

        coroutineScope.launch {
            if (owner == account && account == authSessionMemoryCache.generation.value) {
                requests?.request(targets = targets)
            }
        }
    }

    private suspend fun observeConnection() {
        observeRealtimeConnectionStateUseCase().map { connectionState -> connectionState == RealtimeConnectionState.Connected }
            .distinctUntilChanged().collectLatest { isConnected ->
                _playbackMonitorState.update { state -> state.copy(isConnected = isConnected) }

                if (!isConnected) {
                    pollFallback()
                }
            }
    }

    private suspend fun pollFallback() {
        while (currentCoroutineContext().isActive) {
            delay(duration = REFRESH_INTERVAL_MILLIS.milliseconds)

            if (!_playbackMonitorState.value.isRefreshing) {
                refresh()
            }
        }
    }

    private fun isCurrent(guildId: String, account: Long): Boolean {
        return currentGuildId == guildId && authSessionMemoryCache.generation.value == account
    }

    private fun applySnapshots(guildId: String, snapshots: PlaybackSnapshots, previous: PlaybackSnapshots) {
        val state = _playbackMonitorState.value
        val base = state.currentTrack ?: CurrentTrack(guildId = guildId)

        val track = snapshots.merge(base = base, since = previous)

        if (track == state.currentTrack && state.errorMessage == null) {
            return
        }

        _playbackMonitorState.value = state.copy(
            currentTrack = track,
            lastUpdatedAtMillis = Clock.System.now().toEpochMilliseconds(),
            errorMessage = null
        )
    }

    private fun applyRead(
        result: Resource<CurrentTrack>,
        snapshots: PlaybackSnapshots,
        checkpoint: PlaybackSnapshots
    ) {
        val state = _playbackMonitorState.value

        _playbackMonitorState.value = when (result) {

            Resource.Loading -> state.copy(isRefreshing = true)

            is Resource.Error -> state.copy(isRefreshing = false, errorMessage = result.error.message)

            is Resource.Success -> state.copy(
                currentTrack = snapshots.merge(
                    base = result.data,
                    since = checkpoint
                ),
                isRefreshing = false,
                lastUpdatedAtMillis = Clock.System.now().toEpochMilliseconds(),
                errorMessage = null
            )
        }
    }

    private companion object {
        const val REFRESH_INTERVAL_MILLIS = 15_000L
    }
}
