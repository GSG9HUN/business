package com.dc.melodiasmario.feature.audioeffect.presentation.command

import com.dc.melodiasmario.core.domain.audioeffect.usecase.GetAudioEffectsUseCase
import com.dc.melodiasmario.core.domain.currentuser.usecase.GetCurrentUserUseCase
import com.dc.melodiasmario.core.domain.musicstatus.usecase.GetMusicStatusUseCase
import com.dc.melodiasmario.core.presentation.music.mapper.toMusicStatusUiState
import com.dc.melodiasmario.core.presentation.runAction
import com.dc.melodiasmario.feature.audioeffect.presentation.AudioEffectsEffect
import com.dc.melodiasmario.feature.audioeffect.presentation.mapper.withSnapshot
import com.dc.melodiasmario.feature.audioeffect.presentation.model.DraftUpdate
import com.dc.melodiasmario.feature.audioeffect.presentation.state.AudioEffectsUiState
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.filter
import kotlinx.coroutines.flow.onEach

/** Applies read results through shared Resource handling and rejects superseded foreground or polling responses. */
internal class AudioEffectsReadHandler(
    private val getAudioEffectsUseCase: GetAudioEffectsUseCase,
    private val getCurrentUserUseCase: GetCurrentUserUseCase,
    private val getMusicStatusUseCase: GetMusicStatusUseCase,
    private val uiState: MutableStateFlow<AudioEffectsUiState>,
    private val effects: MutableSharedFlow<AudioEffectsEffect>,
    private val currentGuildIdProvider: () -> String?,
    private val ensureActive: suspend () -> Unit,
    private val onCurrentUserLoaded: (userId: String) -> Unit
) {
    private var snapshotRequestVersion = 0L
    private var invalidation = 0L
    private var covered = 0L
    private var coveredGuild: String? = null
    private var coveredPage: Int? = null

    /** Marks a change on the same presentation dispatcher as the read callbacks. */
    fun markChange(): Long {
        return ++invalidation
    }

    /** Only a successful read started after this change can satisfy the request. */
    suspend fun refreshIfNeeded(ticket: Long) {
        val page = uiState.value.snapshot?.page ?: 1

        if (ticket > covered || coveredGuild != currentGuildIdProvider() || coveredPage != page) {
            refreshSnapshot(draftUpdate = DraftUpdate.PreserveEdits, page = page)
        }
    }

    /** Invalidates an overlapping snapshot read before a mutation or a guild change. */
    fun invalidateSnapshot() {
        snapshotRequestVersion++
    }

    /** Loads the user identity required to match durable command events. */
    suspend fun loadCurrentUser() {
        getCurrentUserUseCase().onEach { ensureActive() }
            .runAction(
                uiState = uiState,
                effects = effects,
                afterSuccessWithData = { user -> onCurrentUserLoaded(user.id) }
            )
    }

    /** Reads stored settings and metadata without enqueuing a mutation; returns whether sound was available. */
    suspend fun refreshSnapshot(
        draftUpdate: DraftUpdate,
        page: Int = uiState.value.snapshot?.page ?: 1,
        forceRefresh: Boolean = false
    ): Boolean {
        val guildId = currentGuildIdProvider() ?: return false
        val requestVersion = ++snapshotRequestVersion
        val checkpoint = invalidation
        var refreshed = false
        getAudioEffectsUseCase(guildId = guildId, page = page, forceRefresh = forceRefresh).onEach { ensureActive() }
            .filter { requestVersion == snapshotRequestVersion }
            .runAction(
                uiState = uiState,
                effects = effects,
                onSuccessWithData = { currentUiState, snapshot ->
                    currentUiState.withSnapshot(snapshot = snapshot, draftUpdate = draftUpdate)
                },
                afterSuccessWithData = { snapshot ->
                    refreshed = snapshot.settings != null

                    if (refreshed && requestVersion == snapshotRequestVersion) {
                        covered = checkpoint
                        coveredGuild = guildId
                        coveredPage = snapshot.page
                    }
                },
                onError = { currentUiState, _ -> currentUiState.copy(loadFailed = true) }
            )
        return refreshed
    }

    /** Loads read-only music information without changing the editable draft. */
    suspend fun loadMusicStatus() {
        val guildId = currentGuildIdProvider() ?: return
        getMusicStatusUseCase(guildId = guildId).onEach { ensureActive() }
            .runAction(
                uiState = uiState,
                effects = effects,
                onLoading = { currentUiState ->
                    currentUiState.copy(musicStatus = null, isMusicStatusLoading = true)
                },
                onSuccessWithData = { currentUiState, musicStatus ->
                    currentUiState.copy(musicStatus = musicStatus.toMusicStatusUiState(), isMusicStatusLoading = false)
                },
                onError = { currentUiState, _ ->
                    currentUiState.copy(musicStatus = null, isMusicStatusLoading = false)
                }
            )
    }
}
