package com.dc.melodiasmario.feature.currenttrack.presentation.command

import com.dc.melodiasmario.core.domain.discovery.usecase.GetCurrentFavoriteUseCase
import com.dc.melodiasmario.core.domain.discovery.usecase.RemoveFavoriteUseCase
import com.dc.melodiasmario.core.domain.discovery.usecase.SaveCurrentFavoriteUseCase
import com.dc.melodiasmario.core.presentation.feedback.FeedbackOperation
import com.dc.melodiasmario.core.presentation.feedback.emitSuccess
import com.dc.melodiasmario.core.presentation.job.PresentationJobHandler
import com.dc.melodiasmario.core.presentation.runAction
import com.dc.melodiasmario.feature.currenttrack.presentation.CurrentTrackEffect
import com.dc.melodiasmario.feature.currenttrack.presentation.state.CurrentTrackFavoriteUiState
import com.dc.melodiasmario.feature.currenttrack.presentation.state.CurrentTrackUiState
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.onEach
import kotlinx.coroutines.flow.update

/** Owns confirmed favorite reads and mutations independently of playback command locking. */
internal class CurrentTrackFavoriteHandler(
    private val getCurrentFavoriteUseCase: GetCurrentFavoriteUseCase,
    private val saveCurrentFavoriteUseCase: SaveCurrentFavoriteUseCase,
    private val removeFavoriteUseCase: RemoveFavoriteUseCase,
    private val uiState: MutableStateFlow<CurrentTrackUiState>,
    private val effects: MutableSharedFlow<CurrentTrackEffect>,
    private val currentGuildIdProvider: () -> String?,
    coroutineScope: CoroutineScope
) {
    private val presentationJobHandler = PresentationJobHandler<JobKey>(coroutineScope = coroutineScope)
    private var favoriteGuildId: String? = null

    /** Cancels favorite work and invalidates the cached source when the guild session changes. */
    fun clear() {
        presentationJobHandler.cancelAll()
        favoriteGuildId = null
    }

    /** Reads favorite status only when the playback source changed, unless explicitly retried. */
    fun loadFavoriteStatus(force: Boolean = false) {
        val guildId = currentGuildIdProvider() ?: return
        val trackUri = uiState.value.playback.currentTrack?.currentTrack?.id
            ?.takeIf { sourceUri -> sourceUri.isNotBlank() }

        if (!force
            && favoriteGuildId == guildId
            && uiState.value.favorite.trackUri == trackUri) {
            return
        }

        presentationJobHandler.cancelAll()
        favoriteGuildId = guildId
        uiState.update { currentUiState ->
            currentUiState.copy(
                favorite = CurrentTrackFavoriteUiState(trackUri = trackUri, isLoading = trackUri != null)
            )
        }

        if (trackUri == null) {
            return
        }

        presentationJobHandler.launchLatest(key = JobKey.Status) {
            getCurrentFavoriteUseCase(guildId = guildId).onEach {
                presentationJobHandler.ensureCurrent()
            }
                .runAction(
                    uiState = uiState,
                    effects = effects,
                    onSuccessWithData = { currentUiState, currentFavorite ->
                        currentUiState.copy(
                            favorite = currentFavorite.takeIf { favorite -> favorite.trackUri == trackUri }
                                ?.let { favorite ->
                                    CurrentTrackFavoriteUiState(trackUri = trackUri, favoriteId = favorite.favoriteId)
                                }
                                ?: currentUiState.favorite.copy(isLoading = false, hasError = true)
                        )
                    },
                    onError = { currentUiState, _ ->
                        currentUiState.copy(
                            favorite = currentUiState.favorite.copy(isLoading = false, hasError = true)
                        )
                    }
                )
        }
    }

    /** Saves or removes the confirmed current favorite; retries a failed status read first. */
    fun toggleFavorite() {
        val guildId = currentGuildIdProvider() ?: return
        val favorite = uiState.value.favorite
        val trackUri = favorite.trackUri ?: return

        when {
            favorite.isLoading -> return
            favorite.hasError -> {
                loadFavoriteStatus(force = true)
                return
            }
        }

        uiState.update { currentUiState -> currentUiState.copy(favorite = favorite.copy(isLoading = true)) }
        presentationJobHandler.launchLatest(key = JobKey.Mutation) {
            when (val favoriteId = favorite.favoriteId) {
                null -> saveFavorite(guildId = guildId, trackUri = trackUri, favorite = favorite)
                else -> removeFavorite(guildId = guildId, trackUri = trackUri, favoriteId = favoriteId, favorite = favorite)
            }
        }
    }

    private suspend fun saveFavorite(guildId: String, trackUri: String, favorite: CurrentTrackFavoriteUiState) {
        saveCurrentFavoriteUseCase(guildId = guildId, expectedUri = trackUri).onEach {
            presentationJobHandler.ensureCurrent()
        }
            .runAction(
                uiState = uiState,
                effects = effects,
                failureEffect = CurrentTrackEffect.Message.FavoriteFailed,
                successOperation = FeedbackOperation.Favorites,
                onSuccessWithData = { currentUiState, savedFavorite ->
                    currentUiState.copy(
                        favorite = savedFavorite.takeIf { savedTrackFavorite ->
                            savedTrackFavorite.trackUri == trackUri
                                && savedTrackFavorite.favoriteId != null
                        }
                            ?.let { savedTrackFavorite ->
                                CurrentTrackFavoriteUiState(trackUri = trackUri, favoriteId = savedTrackFavorite.favoriteId)
                            }
                            ?: favorite.copy(hasError = true)
                    )
                },
                onError = { currentUiState, _ -> currentUiState.copy(favorite = favorite.copy(hasError = true)) },
                afterSuccessWithData = { savedFavorite ->
                    if (savedFavorite.trackUri == trackUri
                        && savedFavorite.favoriteId != null) {
                        effects.emitSuccess(
                            value = CurrentTrackEffect.Message.FavoriteSaved,
                            operation = FeedbackOperation.Favorites
                        )
                    } else {
                        effects.emit(value = CurrentTrackEffect.Message.FavoriteFailed)
                    }
                }
            )
    }

    private suspend fun removeFavorite(
        guildId: String,
        trackUri: String,
        favoriteId: String,
        favorite: CurrentTrackFavoriteUiState
    ) {
        removeFavoriteUseCase(guildId = guildId, favoriteId = favoriteId).onEach {
            presentationJobHandler.ensureCurrent()
        }
            .runAction(
                uiState = uiState,
                effects = effects,
                successEffect = CurrentTrackEffect.Message.FavoriteRemoved,
                successOperation = FeedbackOperation.Favorites,
                failureEffect = CurrentTrackEffect.Message.FavoriteFailed,
                onSuccess = { currentUiState ->
                    currentUiState.copy(favorite = CurrentTrackFavoriteUiState(trackUri = trackUri))
                },
                onError = { currentUiState, _ -> currentUiState.copy(favorite = favorite.copy(hasError = true)) }
            )
    }

    private enum class JobKey {
        Status,
        Mutation
    }
}
