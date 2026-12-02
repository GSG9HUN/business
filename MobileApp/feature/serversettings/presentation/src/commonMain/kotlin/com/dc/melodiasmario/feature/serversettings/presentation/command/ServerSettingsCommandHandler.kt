package com.dc.melodiasmario.feature.serversettings.presentation.command

import com.dc.melodiasmario.core.domain.serversettings.usecase.UpdateServerSettingsUseCase
import com.dc.melodiasmario.core.model.botcontrol.BotControlCommand
import com.dc.melodiasmario.core.model.serversettings.ServerSettingsChange
import com.dc.melodiasmario.core.presentation.runBotCommand
import com.dc.melodiasmario.feature.serversettings.presentation.ServerSettingsEffect
import com.dc.melodiasmario.feature.serversettings.presentation.state.ServerSettingsUiState
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.onEach

/** Runs guild preference commands through the same Resource runner as the player handlers. */
internal class ServerSettingsCommandHandler(
    private val updateServerSettingsUseCase: UpdateServerSettingsUseCase,
    private val uiState: MutableStateFlow<ServerSettingsUiState>,
    private val effects: MutableSharedFlow<ServerSettingsEffect>,
    private val currentGuildIdProvider: () -> String?,
    private val ensureCommandActive: suspend () -> Unit,
    private val onTrackPendingCommand: suspend (command: BotControlCommand) -> Unit
) {

    /** Submits one absolute value; only the coordinator's terminal acknowledgement confirms success. */
    suspend fun handle(change: ServerSettingsChange) {
        val guildId = currentGuildIdProvider() ?: return
        updateServerSettingsUseCase(guildId = guildId, change = change).onEach {
            ensureCommandActive()
        }
            .runBotCommand(
                uiState = uiState,
                effects = effects,
                failureEffect = ServerSettingsEffect.Message.Failed,
                afterAccepted = onTrackPendingCommand
            )
    }
}
