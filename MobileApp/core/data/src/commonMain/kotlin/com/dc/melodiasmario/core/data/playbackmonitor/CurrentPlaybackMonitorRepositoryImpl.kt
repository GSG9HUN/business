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
import com.dc.melodiasmario.core.model.realtime.PlaybackRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.QueueRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeConnectionState
import com.dc.melodiasmario.core.model.realtime.RealtimeTopic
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
import kotlinx.coroutines.flow.combine
import kotlinx.coroutines.flow.distinctUntilChanged
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.flow.flowOn
import kotlinx.coroutines.flow.map
import kotlinx.coroutines.isActive
import kotlinx.coroutines.launch
import kotlinx.coroutines.withTimeoutOrNull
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
    private val notifications = MutableStateFlow(value = CurrentPlaybackMonitorState())
    override val notificationState: StateFlow<CurrentPlaybackMonitorState> = notifications.asStateFlow()

    // All reducers run on Main. Both views share one read worker and one set of snapshots.
    private var currentState: CurrentPlaybackMonitorState
        get() = _playbackMonitorState.value
        set(value) {
            _playbackMonitorState.value = value
            notifications.value = value
        }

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

        currentState = CurrentPlaybackMonitorState(guildId = guildId, isRefreshing = true)

        monitorJob = coroutineScope.launch {
            val monitor = this

            launch {
                authSessionMemoryCache.generation.first { generation -> generation != account }

                if (owner == account && currentGuildId == guildId) {
                    currentState = CurrentPlaybackMonitorState()
                }
                monitor.cancel()
            }

            _playbackMonitorState.subscriptionCount
                .combine(flow = notifications.subscriptionCount) { screens, services ->
                    when {
                        screens > 0 -> setOf(
                            RealtimeTopic.Playback,
                            RealtimeTopic.Volume,
                            RealtimeTopic.Queue,
                            RealtimeTopic.BotStatus
                        )
                        services > 0 -> setOf(RealtimeTopic.Playback)
                        else -> emptySet()
                    }
                }
                .distinctUntilChanged()
                .collectLatest { topics ->
                    if (topics.isNotEmpty()) {
                        observeActiveGuild(guildId = guildId, account = account, topics = topics)
                    }
                }
        }
    }

    private suspend fun observeActiveGuild(guildId: String, account: Long, topics: Set<RealtimeTopic>) {
        coroutineScope {
            val playbackOnly = RealtimeTopic.Queue !in topics
            val resources = if (playbackOnly) {
                setOf(RefreshTarget.Playback)
            } else {
                RefreshTarget.entries.toSet()
            }

            val pending = PendingRefreshes(initial = emptySet())
            val received = MutableStateFlow(value = emptySet<RefreshTarget>())
            var reading = false
            var snapshots = PlaybackSnapshots()
            requests = pending

            launch(start = CoroutineStart.UNDISPATCHED) {
                while (isActive) {
                    val targets = pending.take().intersect(other = resources)

                    if (targets.isEmpty()) {
                        continue
                    }

                    reading = true
                    val checkpoint = snapshots

                    val base = currentState.currentTrack ?: CurrentTrack(guildId = guildId)

                    getCurrentTrackUseCase(guildId = guildId, targets = targets, base = base)
                        .flowOn(context = Dispatchers.Default)
                        .collect { result ->
                            currentCoroutineContext().ensureActive()

                            if (isCurrent(guildId = guildId, account = account)) {
                                applyRead(result = result, snapshots = snapshots, checkpoint = checkpoint)
                            }
                        }
                    reading = false
                }
            }

            launch {
                observeGuildRealtimeUseCase(guildId = guildId, topics = topics)
                    .collect { event ->
                        currentCoroutineContext().ensureActive()

                        if (event.guildId != guildId || !isCurrent(guildId = guildId, account = account)) {
                            return@collect
                        }

                        val previous = snapshots

                        snapshots = previous.accept(event = event)

                        if (snapshots !== previous) {
                            applySnapshots(guildId = guildId, snapshots = snapshots, previous = previous)
                            received.value = when (event) {
                                is PlaybackRealtimeEvent -> received.value + RefreshTarget.Playback
                                is QueueRealtimeEvent -> received.value + RefreshTarget.Queue
                                else -> received.value
                            }
                        }
                    }
            }

            launch {
                val missing = initialReads(playbackOnly = playbackOnly, received = received)
                if (isCurrent(guildId = guildId, account = account)) {
                    if (missing.isEmpty() && !reading) {
                        currentState = currentState.copy(isRefreshing = false)
                    }
                    pending.request(targets = missing)
                }
            }

            try {
                observeConnection()
            } finally {
                if (requests === pending) {
                    requests = null
                }
            }
        }
    }

    private suspend fun initialReads(
        playbackOnly: Boolean,
        received: StateFlow<Set<RefreshTarget>>
    ): Set<RefreshTarget> {
        val expected = if (playbackOnly) {
            setOf(RefreshTarget.Playback)
        } else {
            setOf(RefreshTarget.Playback, RefreshTarget.Queue)
        }

        // Playback includes volume. Only REST supplies the guild name and icon.
        withTimeoutOrNull(timeMillis = INITIAL_SNAPSHOT_WAIT_MILLIS) {
            received.first { delivered -> delivered.containsAll(elements = expected) }
        }

        val missing = expected - received.value
        return if (playbackOnly) missing else missing + RefreshTarget.Guild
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
                currentState = currentState.copy(isConnected = isConnected)

                if (!isConnected) {
                    pollFallback()
                }
            }
    }

    private suspend fun pollFallback() {
        while (currentCoroutineContext().isActive) {
            delay(duration = REFRESH_INTERVAL_MILLIS.milliseconds)

            if (!currentState.isRefreshing) {
                refresh()
            }
        }
    }

    private fun isCurrent(guildId: String, account: Long): Boolean {
        return currentGuildId == guildId && authSessionMemoryCache.generation.value == account
    }

    private fun applySnapshots(guildId: String, snapshots: PlaybackSnapshots, previous: PlaybackSnapshots) {
        val state = currentState
        val base = state.currentTrack ?: CurrentTrack(guildId = guildId)

        val track = snapshots.merge(base = base, since = previous)

        if (track == state.currentTrack && state.errorMessage == null) {
            return
        }

        currentState = state.copy(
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
        val state = currentState

        currentState = when (result) {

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
        const val INITIAL_SNAPSHOT_WAIT_MILLIS = 1_500L
        const val REFRESH_INTERVAL_MILLIS = 15_000L
    }
}
