package com.dc.melodiasmario.core.data.playbackmonitor

import com.dc.melodiasmario.core.common.Resource
import com.dc.melodiasmario.core.data.auth.AuthSessionMemoryCache
import com.dc.melodiasmario.core.domain.currenttrack.usecase.GetCurrentTrackUseCase
import com.dc.melodiasmario.core.domain.playbackmonitor.CurrentPlaybackMonitorRepository
import com.dc.melodiasmario.core.model.currenttrack.CurrentTrack
import com.dc.melodiasmario.core.model.playbackmonitor.CurrentPlaybackMonitorState
import com.dc.melodiasmario.core.model.playbackmonitor.RefreshTarget
import com.dc.melodiasmario.core.model.realtime.AudioEffectsRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEventNames
import com.dc.melodiasmario.core.model.realtime.PlaybackRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.QueueRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeEvent
import com.dc.melodiasmario.core.model.realtime.VersionedRealtimeEvent
import com.dc.melodiasmario.core.realtime.playback.PlaybackAudience
import com.dc.melodiasmario.core.realtime.playback.PlaybackRealtime
import kotlin.time.Clock
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.CoroutineStart
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.Job
import kotlinx.coroutines.SupervisorJob
import kotlinx.coroutines.cancel
import kotlinx.coroutines.channels.BufferOverflow
import kotlinx.coroutines.coroutineScope
import kotlinx.coroutines.currentCoroutineContext
import kotlinx.coroutines.ensureActive
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharedFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asSharedFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.collectLatest
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.flow.flowOn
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
    private val realtime: PlaybackRealtime
) : CurrentPlaybackMonitorRepository {
    private val coroutineScope = CoroutineScope(context = SupervisorJob() + Dispatchers.Main.immediate)
    private val acceptedChanges = MutableSharedFlow<RealtimeEvent>(extraBufferCapacity = 32)
    override val changes: SharedFlow<RealtimeEvent> = acceptedChanges.asSharedFlow()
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

        val pending = PendingRefreshes(initial = emptySet())
        requests = pending
        monitorJob = coroutineScope.launch {
            val monitor = this

            launch {
                authSessionMemoryCache.generation.first { generation -> generation != account }

                if (owner == account && currentGuildId == guildId) {
                    requests = null
                    currentState = CurrentPlaybackMonitorState()
                }
                monitor.cancel()
            }

            realtime.audience(
                screens = _playbackMonitorState.subscriptionCount,
                notifications = notifications.subscriptionCount
            ).collectLatest { audience ->
                if (audience != null) {
                    observeActiveGuild(guildId = guildId, account = account, audience = audience, pending = pending)
                }
            }
        }
    }

    private suspend fun publishAudioEffectsChange(event: AudioEffectsRealtimeEvent, playbackOnly: Boolean) {
        if (playbackOnly || event.reset) {
            return
        }

        if (event.eventName != MobileRealtimeEventNames.AUDIO_EFFECTS_CHANGED) {
            return
        }

        acceptedChanges.emit(value = event)
    }

    private suspend fun observeActiveGuild(guildId: String, account: Long, audience: PlaybackAudience, pending: PendingRefreshes) {
        coroutineScope {
            val playbackOnly = audience == PlaybackAudience.Notification
            val resources = if (playbackOnly) {
                setOf(RefreshTarget.Playback)
            } else {
                RefreshTarget.entries.toSet()
            }

            val received = MutableStateFlow(value = emptySet<RefreshTarget>())
            var reading = false
            var snapshots = PlaybackSnapshots()

            launch(start = CoroutineStart.UNDISPATCHED) {
                while (isActive) {
                    val targets = pending.take(allowed = resources)
                    reading = true
                    val checkpoint = snapshots

                    val base = currentState.currentTrack ?: CurrentTrack(guildId = guildId)

                    try {
                        getCurrentTrackUseCase(guildId = guildId, targets = targets, base = base)
                            .flowOn(context = Dispatchers.Default)
                            .collect { result ->
                                currentCoroutineContext().ensureActive()
                                if (isCurrent(guildId = guildId, account = account)) {
                                    applyRead(result = result, snapshots = snapshots, checkpoint = checkpoint)
                                }
                            }
                    } catch (cancelled: CancellationException) {
                        // A screen/notification transition cancels the reader, but keeps this guild's demand.
                        pending.request(targets = targets)
                        throw cancelled
                    } finally {
                        reading = false
                    }
                }
            }

            launch {
                realtime.events(guildId = guildId, audience = audience).collect { event ->
                    currentCoroutineContext().ensureActive()

                    if (event.guildId != guildId || !isCurrent(guildId = guildId, account = account)) {
                        return@collect
                    }

                    if (event is AudioEffectsRealtimeEvent) {
                        publishAudioEffectsChange(event = event, playbackOnly = playbackOnly)
                        return@collect
                    }

                    val previous = snapshots
                    val updated = previous.accept(event = event)

                    if (updated === previous) {
                        return@collect
                    }

                    snapshots = updated

                    applySnapshots(guildId = guildId, snapshots = updated, previous = previous)

                    received.value = when (event) {
                        is PlaybackRealtimeEvent -> received.value + RefreshTarget.Playback

                        is QueueRealtimeEvent -> received.value + RefreshTarget.Queue

                        else -> received.value
                    }

                    if (!playbackOnly && event is VersionedRealtimeEvent && !event.reset) {
                        acceptedChanges.emit(value = event)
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

            observeConnection(resources = resources)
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

    private suspend fun observeConnection(resources: Set<RefreshTarget>) {
        realtime.fallback.observe(onConnectionChanged = { connected ->
            currentState = currentState.copy(isConnected = connected) })
        {
            if (!currentState.isRefreshing) {
                refresh(targets = resources)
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
    }
}
