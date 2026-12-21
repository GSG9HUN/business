package com.dc.melodiasmario.feature.guild.presentation

import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import com.dc.melodiasmario.core.common.Resource
import com.dc.melodiasmario.core.domain.currentuser.usecase.GetCurrentUserUseCase
import com.dc.melodiasmario.core.domain.guild.usecase.GetGuildUseCase
import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveRealtimeConnectionStateUseCase
import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveUserRealtimeUseCase
import com.dc.melodiasmario.core.model.guild.Guild
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEventNames
import com.dc.melodiasmario.core.presentation.job.PresentationJobHandler
import com.dc.melodiasmario.core.presentation.realtime.RealtimeRefreshObserver
import com.dc.melodiasmario.core.presentation.realtime.whileScreenVisible
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharedFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asSharedFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.conflate
import kotlinx.coroutines.flow.filter
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch
import org.koin.core.annotation.KoinViewModel

/**
 * Coordinates guild selector events, observable UI state, and one-time effects.
 */
@KoinViewModel
class GuildSelectorViewModel(
    private val getGuildUseCase: GetGuildUseCase,
    private val getCurrentUserUseCase: GetCurrentUserUseCase,
    private val observeUserRealtimeUseCase: ObserveUserRealtimeUseCase,
    private val observeRealtimeConnectionStateUseCase: ObserveRealtimeConnectionStateUseCase
) : ViewModel() {
    private val _uiState = MutableStateFlow(value = GuildSelectorUiState())

    /**
     * Read-only presentation state observed by UI consumers.
     */
    val uiState: StateFlow<GuildSelectorUiState> = _uiState.asStateFlow()
    private val events = MutableSharedFlow<GuildSelectorEvent>(extraBufferCapacity = 64)
    private val _effect = MutableSharedFlow<GuildSelectorEffect>()

    private val presentationJobHandler = PresentationJobHandler<JobKey>(
        coroutineScope = viewModelScope
    )
    /**
     * One-time presentation outcomes observed by UI consumers.
     */
    val effect: SharedFlow<GuildSelectorEffect> = _effect.asSharedFlow()

    private val isScreenVisible = MutableStateFlow(value = false)

    private val realtimeRefreshObserver = RealtimeRefreshObserver(
        connectionState = observeRealtimeConnectionStateUseCase(),
        refreshIntervalMillis = FALLBACK_INTERVAL_MILLIS
    )

    init {
        collectEvents()
        observeGuildChanges()
        observeConnection()
    }

    /** Updates whether screen-specific synchronization is allowed. */
    fun setScreenVisible(visible: Boolean) {
        isScreenVisible.value = visible
    }

    /**
     * Submits a user or lifecycle event to the feature event-processing flow.
     */
    fun onEvent(event: GuildSelectorEvent) {
        viewModelScope.launch {
            events.emit(value = event)
        }
    }

    private fun collectEvents() {
        viewModelScope.launch {
            events.collect { event ->
                handleEvent(event = event)
            }
        }
    }

    private suspend fun handleEvent(event: GuildSelectorEvent) {
        when (event) {
            GuildSelectorEvent.GetGuilds -> getGuilds()
            GuildSelectorEvent.RefreshClicked -> getGuilds()
            GuildSelectorEvent.AvatarClicked -> navigateToProfile()
            is GuildSelectorEvent.GuildClicked -> navigateToPlaylists(guildId = event.guildId)
            is GuildSelectorEvent.SearchQueryChanged -> onQueryChange(query = event.query)
            GuildSelectorEvent.GetCurrentUser -> loadCurrentUser()
        }
    }

    private suspend fun loadCurrentUser() {
        getCurrentUserUseCase()
            .collect { result ->
                when (result) {
                    is Resource.Success -> {
                        _uiState.update { currentUiState ->
                            currentUiState.copy(currentUser = result.data)
                        }
                    }

                    is Resource.Error -> Unit

                    Resource.Loading -> Unit
                }
            }
    }

    private suspend fun getGuilds() {
        getGuildUseCase()
            .collect { result ->
                when (result) {
                    Resource.Loading -> onGetGuildsLoading()

                    is Resource.Success -> onGetGuildsSuccess(guilds = result.data)

                    is Resource.Error -> onGetGuildsError(error = result.error)
                }
            }
    }

    private fun onQueryChange(query: String) {
        _uiState.update { currentUiState ->
            currentUiState.copy(
                searchQuery = query,
                filteredGuilds = filterGuilds(guilds = currentUiState.guilds, query = query)
            )
        }
    }

    private suspend fun navigateToPlaylists(guildId: String) {
        _effect.emit(value = GuildSelectorEffect.NavigateToPlaylists(guildId = guildId))
    }

    private suspend fun navigateToProfile() {
        _effect.emit(value = GuildSelectorEffect.NavigateToProfile)
    }

    private fun filterGuilds(
        guilds: List<Guild>,
        query: String
    ): List<Guild> = query.takeUnless { searchQuery -> searchQuery.isBlank() }
        ?.let { searchQuery ->
            guilds.filter { guild -> guild.name.contains(other = searchQuery, ignoreCase = true) }
        }
        ?: guilds

    private fun onGetGuildsLoading() {
        _uiState.update { currentUiState ->
            currentUiState.copy(
                isLoading = true,
                errorMessage = null
            )
        }
    }

    private fun onGetGuildsSuccess(guilds: List<Guild>) {
        _uiState.update { currentUiState ->
            currentUiState.copy(
                isLoading = false,
                guilds = guilds,
                filteredGuilds = filterGuilds(guilds = guilds, query = currentUiState.searchQuery),
                errorMessage = null
            )
        }
    }

    private fun observeGuildChanges() {
        presentationJobHandler.launchIfIdle(key = JobKey.Realtime) {
            observeUserRealtimeUseCase()
                .whileScreenVisible(isVisible = isScreenVisible)
                .filter { userEvent -> userEvent.eventName in GUILD_EVENT_NAMES }
                .conflate()
                .collect {
                    presentationJobHandler.ensureCurrent()

                    if (isScreenVisible.value) {
                        onEvent(event = GuildSelectorEvent.RefreshClicked)
                    }
                }
        }
    }

    private fun observeConnection() {
        presentationJobHandler.launchIfIdle(key = JobKey.Connection) {
            realtimeRefreshObserver.observeWhileVisible(isVisible = isScreenVisible) {
                _uiState.first { guildSelectorState -> !guildSelectorState.isLoading }

                onEvent(event = GuildSelectorEvent.RefreshClicked)
            }
        }
    }

    private fun onGetGuildsError(error: Throwable) {
        _uiState.update { currentUiState ->
            currentUiState.copy(
                isLoading = false,
                errorMessage = error.message
            )
        }
    }

    override fun onCleared() {
        presentationJobHandler.cancelAll()
        super.onCleared()
    }

    private companion object {
        const val FALLBACK_INTERVAL_MILLIS = 60_000L

        val GUILD_EVENT_NAMES = setOf(
            MobileRealtimeEventNames.GuildListChanged,
            MobileRealtimeEventNames.GuildAccessChanged
        )
    }

    private enum class JobKey {
        Realtime,
        Connection
    }
}
