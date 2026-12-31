package com.dc.melodiasmario.feature.audioeffect.presentation.command

import com.dc.melodiasmario.core.common.Resource
import com.dc.melodiasmario.core.domain.audioeffect.usecase.ApplyAudioEffectsUseCase
import com.dc.melodiasmario.core.domain.audioeffect.usecase.SaveAudioEffectPresetUseCase
import com.dc.melodiasmario.core.domain.currenttrack.usecase.PauseUseCase
import com.dc.melodiasmario.core.domain.currenttrack.usecase.PlayUseCase
import com.dc.melodiasmario.core.model.audioeffect.AudioEffectCommand
import com.dc.melodiasmario.core.model.botcontrol.BotControlCommand
import com.dc.melodiasmario.core.presentation.feedback.FeedbackOperation
import com.dc.melodiasmario.core.presentation.feedback.emitSuccess
import com.dc.melodiasmario.core.presentation.runBotCommand
import com.dc.melodiasmario.feature.audioeffect.presentation.AudioEffectsEffect
import com.dc.melodiasmario.feature.audioeffect.presentation.AudioEffectsEvent
import com.dc.melodiasmario.feature.audioeffect.presentation.mapper.changedCommands
import com.dc.melodiasmario.feature.audioeffect.presentation.mapper.changedEqualizerCommands
import com.dc.melodiasmario.feature.audioeffect.presentation.mapper.profileCommand
import com.dc.melodiasmario.feature.audioeffect.presentation.model.DraftUpdate
import com.dc.melodiasmario.feature.audioeffect.presentation.state.AudioEffectsUiState
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.onEach
import kotlinx.coroutines.flow.update

/** Coordinates authorized editor commands through shared acceptance handling and durable completion callbacks. */
internal class AudioEffectsCommandHandler(
    private val applyAudioEffectsUseCase: ApplyAudioEffectsUseCase,
    private val saveAudioEffectPresetUseCase: SaveAudioEffectPresetUseCase,
    private val playUseCase: PlayUseCase,
    private val pauseUseCase: PauseUseCase,
    private val uiState: MutableStateFlow<AudioEffectsUiState>,
    private val effects: MutableSharedFlow<AudioEffectsEffect>,
    private val currentGuildIdProvider: () -> String?,
    private val ensureActive: suspend () -> Unit,
    private val refreshSnapshot: suspend (draftUpdate: DraftUpdate) -> Boolean,
    private val refreshPlayback: suspend () -> Unit,
    private val onTrackPendingCommand: suspend (
        command: BotControlCommand,
        invalidatesSoundOnTimeout: Boolean,
        onSucceeded: suspend () -> Unit
    ) -> Unit
) {
    /** Dispatches mutations after the owner has acquired its command lock. */
    suspend fun handle(event: AudioEffectsEvent) {
        val guildId = currentGuildIdProvider() ?: return

        when (event) {
            AudioEffectsEvent.PlayPauseClicked -> playPause(guildId = guildId)
            AudioEffectsEvent.ApplyEqualizer -> {
                val state = uiState.value
                apply(
                    guildId = guildId,
                    commands = state.draft.changedEqualizerCommands(confirmedSettings = state.snapshot?.settings),
                    draftUpdate = DraftUpdate.EqualizerOnly
                )
            }
            AudioEffectsEvent.Apply -> apply(
                guildId = guildId,
                commands = uiState.value.draft.changedCommands(confirmedSettings = uiState.value.snapshot?.settings)
            )
            AudioEffectsEvent.Reset -> apply(guildId = guildId, commands = listOf(element = AudioEffectCommand.Reset))
            is AudioEffectsEvent.ProfileSelected -> {
                val command = profileCommand(profile = event.profile) ?: return
                apply(guildId = guildId, commands = listOf(element = command))
            }
            is AudioEffectsEvent.CustomPresetSelected -> apply(
                guildId = guildId,
                commands = listOf(element = AudioEffectCommand.ApplyPreset(name = event.name))
            )
            is AudioEffectsEvent.SavePreset -> savePreset(guildId = guildId, event = event)
            is AudioEffectsEvent.DeletePreset -> {

                if (uiState.value.snapshot?.canManagePresets == true) {
                    apply(
                        guildId = guildId,
                        commands = listOf(element = AudioEffectCommand.DeletePreset(name = event.name)),
                        draftUpdate = DraftUpdate.PreserveEdits,
                        completionEffect = AudioEffectsEffect.Message.PresetDeleted
                    )
                }
            }
            else -> Unit
        }
    }

    private suspend fun savePreset(guildId: String, event: AudioEffectsEvent.SavePreset) {
        if (uiState.value.snapshot?.canManagePresets != true
            || !event.name.matches(regex = Regex(pattern = "[A-Za-z0-9_-]{1,32}"))) {
            return
        }

        execute(
            commandFlow = saveAudioEffectPresetUseCase(
                guildId = guildId,
                name = event.name,
                commands = uiState.value.draft.changedCommands(confirmedSettings = uiState.value.snapshot?.settings),
                overwrite = event.overwrite
            ),
            draftUpdate = DraftUpdate.PreserveEdits,
            completionEffect = AudioEffectsEffect.Message.PresetSaved
        )
    }

    private suspend fun apply(
        guildId: String,
        commands: List<AudioEffectCommand>,
        draftUpdate: DraftUpdate = DraftUpdate.ReplaceAll,
        completionEffect: AudioEffectsEffect.Message = AudioEffectsEffect.Message.Applied
    ) {
        if (commands.isEmpty()) {
            return
        }

        execute(
            commandFlow = applyAudioEffectsUseCase(guildId = guildId, commands = commands),
            draftUpdate = draftUpdate,
            completionEffect = completionEffect
        )
    }

    private suspend fun execute(
        commandFlow: Flow<Resource<BotControlCommand>>,
        draftUpdate: DraftUpdate,
        completionEffect: AudioEffectsEffect.Message
    ) {
        commandFlow.onEach { ensureActive() }
            .runBotCommand(
                uiState = uiState,
                effects = effects,
                failureEffect = AudioEffectsEffect.Message.Failed,
                onError = { currentUiState, _ -> currentUiState.copy(loadFailed = true) },
                afterAccepted = { command ->
                    onTrackPendingCommand(command, true) {
                        val refreshed = refreshSnapshot(draftUpdate)
                        ensureActive()
                        uiState.update { currentUiState -> currentUiState.copy(synchronized = refreshed) }

                        if (refreshed) {
                            val operation = if (completionEffect == AudioEffectsEffect.Message.Applied) {
                                FeedbackOperation.Effects
                            } else {
                                FeedbackOperation.Presets
                            }

                            effects.emitSuccess(value = completionEffect, operation = operation)
                        }
                    }
                }
            )
    }

    private suspend fun playPause(guildId: String) {
        if (!uiState.value.isConnected) {
            return
        }

        val commandFlow = if (uiState.value.currentTrack?.isPlaying == true) {
            pauseUseCase(guildId = guildId)
        } else {
            playUseCase(guildId = guildId)
        }
        commandFlow.onEach { ensureActive() }
            .runBotCommand(
                uiState = uiState,
                effects = effects,
                failureEffect = AudioEffectsEffect.Message.Failed,
                onError = { currentUiState, _ -> currentUiState.copy(loadFailed = true) },
                afterAccepted = { command -> onTrackPendingCommand(command, false, refreshPlayback) }
            )
    }
}
