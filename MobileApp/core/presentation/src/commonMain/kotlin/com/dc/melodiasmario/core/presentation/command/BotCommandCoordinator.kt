package com.dc.melodiasmario.core.presentation.command

import com.dc.melodiasmario.core.model.botcontrol.BotControlCommand
import com.dc.melodiasmario.core.model.realtime.BotControlCommandRealtimeEvent
import com.dc.melodiasmario.core.model.realtime.RealtimeEvent
import com.dc.melodiasmario.core.presentation.BotCommandRealtimeObserver
import kotlin.time.Duration.Companion.milliseconds
import kotlinx.coroutines.CompletableDeferred
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.withTimeoutOrNull
import com.dc.melodiasmario.core.common.Resource
import kotlinx.coroutines.flow.emptyFlow
import kotlinx.coroutines.flow.filter
import kotlinx.coroutines.flow.filterIsInstance
import kotlinx.coroutines.flow.firstOrNull
import kotlinx.coroutines.flow.map
import kotlinx.coroutines.flow.mapNotNull
import kotlinx.coroutines.launch

/**
 * Matches accepted commands to terminal realtime events within the selected guild.
 *
 * Keeps early events until HTTP acceptance, supports concurrent distinct command IDs,
 * and returns a terminal result without owning feature state or feedback.
 * Call its methods on the supplied scope's serialized dispatcher (the UI dispatcher in ViewModels).
 */
class BotCommandCoordinator(
    coroutineScope: CoroutineScope,
    observeGuildRealtime: (guildId: String) -> Flow<RealtimeEvent>,
    private val currentUserIdProvider: () -> String? = { null },
    private val observeCommandStatus: (
        guildId: String,
        commandId: String,
        timeoutMillis: Long
    ) -> Flow<Resource<BotControlCommand>> = { _, _, _ -> emptyFlow() }
) {
    private var guildId: String? = null
    private var generation = 0L
    private val completed = linkedMapOf<String, TerminalEvent>()
    private val pending = mutableMapOf<String, CompletableDeferred<BotCommandResult>>()
    private val botCommandRealtimeObserver = BotCommandRealtimeObserver(
        coroutineScope = coroutineScope,
        observeGuildRealtime = observeGuildRealtime,
        onSucceeded = { commandEvent -> onTerminal(event = commandEvent, result = BotCommandResult.Succeeded) },
        onFailed = { commandEvent ->
            onTerminal(
                event = commandEvent,
                result = BotCommandResult.Failed(
                    errorKey = commandEvent.errorKey
                )
            )
        }
    )

    init {
        require(value = DEFAULT_TIMEOUT_MILLIS.milliseconds > 0.milliseconds) {
            "Command timeout must be positive"
        }
    }

    /**
     * Starts bot command coordinator for the supplied configuration.
     */
    fun start(guildId: String) {

        if (this.guildId == guildId) {
            return
        }

        clear()

        this.guildId = guildId
        botCommandRealtimeObserver.start(guildId = guildId)
    }

    /**
     * Awaits the matching terminal command event, retaining early events and returning a timeout when necessary.
     */
    /**
     * Awaits terminal command completion through realtime or REST recovery.
     * Cancels pending recovery work when the command or guild session ends.
     */
    suspend fun awaitCompletion(command: BotControlCommand): BotCommandResult {
        val selectedGuildId = checkNotNull(value = guildId) {
            "Start guild observation before awaiting a command"
        }

        command.toTerminalResult()
            ?.let { terminalResult -> return terminalResult }

        completed.remove(key = command.commandId)
            ?.takeIf { terminalEvent ->
                matchesUser(event = terminalEvent.event)
            }?.let { terminalEvent -> return terminalEvent.result }

        check(value = command.commandId !in pending) {
            "This command already has an active waiter"
        }

        val waiter = CompletableDeferred<BotCommandResult>()
        val commandGeneration = generation
        val commandUserId = currentUserIdProvider()

        pending[command.commandId] = waiter

        fun isPendingCommand(): Boolean = commandGeneration == generation && pending[command.commandId] === waiter
        fun isCurrentCommand(): Boolean = isPendingCommand() && selectedGuildId == guildId &&
            (commandUserId == null || commandUserId == currentUserIdProvider())

        try {

            return withTimeoutOrNull(timeout = DEFAULT_TIMEOUT_MILLIS.milliseconds) {
                val fallbackJob = launch {

                    observeCommandStatus(
                        selectedGuildId,
                        command.commandId,
                        DEFAULT_TIMEOUT_MILLIS
                    )
                        .filterIsInstance<Resource.Success<BotControlCommand>>()
                        .map { it.data }
                        .filter {
                            it.commandId == command.commandId &&
                                it.type == command.type
                        }
                        .mapNotNull { it.toTerminalResult() }
                        .firstOrNull()
                        ?.takeIf { isCurrentCommand() }
                        ?.let { waiter.complete(value = it) }
                }

                try {
                    waiter.await()
                } finally {
                    fallbackJob.cancel()
                }
            } ?: BotCommandResult.TimedOut
        } finally {
            if (isPendingCommand()) {
                pending.remove(key = command.commandId)
                completed.remove(key = command.commandId)
            }
            waiter.cancel()
        }
    }


    /**
     * Awaits terminal completion and dispatches the matching feature callback.
     * Runs onCompleted before the outcome callback; cancellation propagates without invoking callbacks.
     */
    suspend fun handleCompletion(
        command: BotControlCommand,
        onSucceeded: suspend () -> Unit,
        onFailed: suspend (errorKey: String?) -> Unit,
        onTimedOut: suspend () -> Unit,
        onCompleted: suspend () -> Unit = {}
    ) {
        val result = awaitCompletion(command = command)
        onCompleted()

        when (result) {
            BotCommandResult.Succeeded -> onSucceeded()
            is BotCommandResult.Failed -> onFailed(result.errorKey)
            BotCommandResult.TimedOut -> onTimedOut()
        }
    }

    private fun onTerminal(event: BotControlCommandRealtimeEvent, result: BotCommandResult) {

        if (event.guildId != guildId || !matchesUser(event = event)) {
            return
        }

        val waiter = pending[event.commandId]

        waiter?.also { waiter.complete(value = result) } ?: run {
            completed[event.commandId] = TerminalEvent(event = event, result = result)

            while (completed.size > MAX_EARLY_EVENTS) {
                completed.remove(key = completed.keys.first())
            }
        }
    }

    private fun matchesUser(event: BotControlCommandRealtimeEvent): Boolean {
        val userId = currentUserIdProvider()

        return userId == null || event.userId == userId
    }

    /**
     * Clears the state and resources owned by BotCommandCoordinator.
     */
    fun clear() {
        generation++
        botCommandRealtimeObserver.clear()
        guildId = null
        pending.values.forEach { pendingCompletion -> pendingCompletion.cancel() }
        pending.clear()
        completed.clear()
    }


    private fun BotControlCommand.toTerminalResult(): BotCommandResult? {
        return when (state.lowercase()) {
            COMMAND_DONE,
            COMMAND_SUCCEEDED -> BotCommandResult.Succeeded

            COMMAND_FAILED,
            COMMAND_INTERRUPTED -> BotCommandResult.Failed(
                errorKey = errorKey
            )

            else -> null
        }
    }

    private data class TerminalEvent(
        val event: BotControlCommandRealtimeEvent,
        val result: BotCommandResult
    )

    private companion object {
        const val MAX_EARLY_EVENTS = 64
        const val DEFAULT_TIMEOUT_MILLIS = 30_000L

        const val COMMAND_DONE = "done"
        const val COMMAND_SUCCEEDED = "succeeded"
        const val COMMAND_FAILED = "failed"
        const val COMMAND_INTERRUPTED = "interrupted"
    }
}
