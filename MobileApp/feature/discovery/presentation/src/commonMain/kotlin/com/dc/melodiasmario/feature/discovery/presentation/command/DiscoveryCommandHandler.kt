package com.dc.melodiasmario.feature.discovery.presentation.command

import com.dc.melodiasmario.core.domain.currenttrack.usecase.NextTrackUseCase
import com.dc.melodiasmario.core.domain.currenttrack.usecase.PauseUseCase
import com.dc.melodiasmario.core.domain.currenttrack.usecase.PlayUseCase
import com.dc.melodiasmario.core.domain.currenttrack.usecase.SeekTrackUseCase
import com.dc.melodiasmario.core.domain.discovery.usecase.RemoveFavoriteUseCase
import com.dc.melodiasmario.core.domain.queue.usecase.AddToQueueUseCase
import com.dc.melodiasmario.core.model.botcontrol.BotControlCommand
import com.dc.melodiasmario.core.model.discovery.DiscoverySection
import com.dc.melodiasmario.core.model.playbackmonitor.CurrentPlaybackMonitorState
import com.dc.melodiasmario.core.presentation.feedback.FeedbackOperation
import com.dc.melodiasmario.core.presentation.runAction
import com.dc.melodiasmario.core.presentation.runBotCommand
import com.dc.melodiasmario.feature.discovery.presentation.DiscoveryEffect
import com.dc.melodiasmario.feature.discovery.presentation.DiscoveryEvent
import com.dc.melodiasmario.feature.discovery.presentation.DiscoveryUiState
import com.dc.melodiasmario.feature.discovery.presentation.LyricsPlayback
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.onEach

/** Coordinates discovery command operations and their presentation callbacks. */
internal class DiscoveryCommandHandler(
    private val addToQueueUseCase: AddToQueueUseCase,
    private val nextTrackUseCase: NextTrackUseCase,
    private val pauseUseCase: PauseUseCase,
    private val playUseCase: PlayUseCase,
    private val seekTrackUseCase: SeekTrackUseCase,
    private val removeFavoriteUseCase: RemoveFavoriteUseCase,
    private val uiState: MutableStateFlow<DiscoveryUiState>,
    private val effects: MutableSharedFlow<DiscoveryEffect>,
    private val currentGuildIdProvider: () -> String?,
    private val currentPlaybackProvider: () -> CurrentPlaybackMonitorState,
    private val ensureCommandActive: suspend () -> Unit,
    private val onTrackPendingCommand: suspend (command: BotControlCommand, successEffect: DiscoveryEffect.Message) -> Unit,
    private val onFavoritesChanged: () -> Unit
) {

    /** Dispatches the supplied event to the appropriate command operation. */
    suspend fun handle(event: DiscoveryEvent) {
        when (event) {
            is DiscoveryEvent.AddToQueue -> addToQueue(event = event)
            is DiscoveryEvent.RemoveFavorite -> removeFavorite(event = event)
            is DiscoveryEvent.SeekToLyric -> seekToLyric(event = event)
            DiscoveryEvent.Skip -> nextTrack()
            DiscoveryEvent.PlayPause -> playPause()
            else -> Unit
        }
    }

    private suspend fun addToQueue(event: DiscoveryEvent.AddToQueue) {
        val guildId = currentGuildIdProvider() ?: return
        addToQueueUseCase(guildId = guildId, query = event.track.uri).onEach {
            ensureCommandActive()
        }
            .runBotCommand(
                uiState = uiState,
                effects = effects,
                failureEffect = DiscoveryEffect.Message.Failed,
                afterAccepted = { command -> onTrackPendingCommand(command, DiscoveryEffect.Message.Added) }
            )
    }

    private suspend fun removeFavorite(event: DiscoveryEvent.RemoveFavorite) {
        val guildId = currentGuildIdProvider() ?: return
        removeFavoriteUseCase(guildId = guildId, favoriteId = event.favoriteId).onEach {
            ensureCommandActive()
        }
            .runAction(
                uiState = uiState,
                effects = effects,
                successEffect = DiscoveryEffect.Message.Removed,
                successOperation = FeedbackOperation.Favorites,
                failureEffect = DiscoveryEffect.Message.Failed,
                afterSuccess = { onFavoritesChanged() }
            )
    }

    private suspend fun seekToLyric(event: DiscoveryEvent.SeekToLyric) {
        val guildId = currentGuildIdProvider() ?: return
        val playback = currentPlaybackProvider()
        val track = playback.currentTrack?.currentTrack
        val discoveryState = uiState.value
        val targetSeconds = event.timestampMillis / LyricsPlayback.MILLIS_PER_SECOND
        val knownLine = discoveryState.content.lines.any { line -> line.timestampMillis == event.timestampMillis }

        if (playback.guildId != guildId
            || playback.currentTrack?.guildId != guildId
            || !playback.isConnected
            || track?.isSeekable != true
            || event.expectedPlaybackOperationId.isBlank()
            || track.playbackOperationId != event.expectedPlaybackOperationId
            || targetSeconds !in 0L until track.durationSeconds.toLong()
            || discoveryState.section != DiscoverySection.Lyrics
            || !knownLine) {
            effects.emit(value = DiscoveryEffect.Message.Failed)
            return
        }

        seekTrackUseCase(
            guildId = guildId,
            positionSeconds = targetSeconds.toInt(),
            expectedPlaybackOperationId = event.expectedPlaybackOperationId
        ).onEach { ensureCommandActive() }
            .runBotCommand(
                uiState = uiState,
                effects = effects,
                failureEffect = DiscoveryEffect.Message.Failed,
                afterAccepted = { command ->
                    onTrackPendingCommand(command, DiscoveryEffect.Message.PlaybackChanged(commandType = command.type))
                }
            )
    }

    private suspend fun nextTrack() {
        val guildId = currentGuildIdProvider() ?: return

        if (!canControlPlayback(guildId = guildId)) {
            return
        }

        nextTrackUseCase(guildId = guildId).onEach {
            ensureCommandActive()
        }
            .runBotCommand(
                uiState = uiState,
                effects = effects,
                failureEffect = DiscoveryEffect.Message.Failed,
                afterAccepted = { command -> onTrackPendingCommand(command, DiscoveryEffect.Message.PlaybackChanged(commandType = command.type))}
            )
    }

    private suspend fun playPause() {
        val guildId = currentGuildIdProvider() ?: return

        if (!canControlPlayback(guildId = guildId)) {
            return
        }

        val commandFlow = if (currentPlaybackProvider().currentTrack?.isPlaying == true) {
            pauseUseCase(guildId = guildId)
        } else {
            playUseCase(guildId = guildId)
        }
        commandFlow.onEach {
            ensureCommandActive()
        }
            .runBotCommand(
                uiState = uiState,
                effects = effects,
                failureEffect = DiscoveryEffect.Message.Failed,
                afterAccepted = { command -> onTrackPendingCommand(command, DiscoveryEffect.Message.PlaybackChanged(commandType = command.type)) }
            )
    }

    private suspend fun canControlPlayback(guildId: String): Boolean {
        val playback = currentPlaybackProvider()

        if (playback.guildId != guildId
            || !playback.isConnected
            || playback.currentTrack?.currentTrack == null) {
            effects.emit(value = DiscoveryEffect.Message.Failed)
            return false
        }

        return true
    }
}
