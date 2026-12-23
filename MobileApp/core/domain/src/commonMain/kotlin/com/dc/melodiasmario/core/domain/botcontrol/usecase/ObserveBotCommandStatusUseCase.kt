package com.dc.melodiasmario.core.domain.botcontrol.usecase

import com.dc.melodiasmario.core.common.Resource
import com.dc.melodiasmario.core.domain.botcontrol.BotControlRepository
import com.dc.melodiasmario.core.domain.realtime.RealtimeRepository
import com.dc.melodiasmario.core.model.botcontrol.BotControlCommand
import com.dc.melodiasmario.core.model.realtime.RealtimeConnectionState
import kotlin.coroutines.cancellation.CancellationException
import kotlinx.coroutines.currentCoroutineContext
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.channelFlow
import kotlinx.coroutines.flow.collectLatest
import kotlinx.coroutines.flow.conflate
import kotlinx.coroutines.flow.distinctUntilChanged
import kotlinx.coroutines.flow.map
import kotlinx.coroutines.isActive
import kotlinx.coroutines.launch
import kotlinx.coroutines.withTimeoutOrNull
import org.koin.core.annotation.Factory

/** Recovers command completion when realtime delivery is unavailable. */
@Factory
class ObserveBotCommandStatusUseCase(
    private val botControlRepository: BotControlRepository,
    private val realtimeRepository: RealtimeRepository
) {

    /**
     * Observes a pending command until the caller cancels collection.
     * Connected sessions perform only a final recovery check.
     */
    operator fun invoke(
        guildId: String,
        commandId: String,
        timeoutMillis: Long
    ): Flow<Resource<BotControlCommand>> {
        return observeStatusRequests(timeoutMillis = timeoutMillis)
            .conflate()
            .map {
                readStatus(
                    guildId = guildId,
                    commandId = commandId
                )
            }
    }

    private fun observeStatusRequests(timeoutMillis: Long): Flow<Unit> = channelFlow {
        launch {
            val recoveryDelay = (timeoutMillis - FINAL_CHECK_MARGIN_MILLIS)
                .coerceAtLeast(minimumValue = timeoutMillis / 2)

            delay(timeMillis = recoveryDelay)

            if (realtimeRepository.connectionState.value == RealtimeConnectionState.Connected) {
                send(element = Unit)
            }
        }

        var wasDisconnected = false

        realtimeRepository.connectionState
            .map { connectionState ->
                connectionState == RealtimeConnectionState.Connected
            }
            .distinctUntilChanged()
            .collectLatest { isConnected ->

                when {
                    isConnected && wasDisconnected -> {
                        send(element = Unit)
                        wasDisconnected = false
                    }

                    !isConnected -> {
                        wasDisconnected = true

                        while (currentCoroutineContext().isActive) {
                            delay(timeMillis = STATUS_INTERVAL_MILLIS)
                            send(element = Unit)
                        }
                    }
                }
            }
    }

    private suspend fun readStatus(
        guildId: String,
        commandId: String
    ): Resource<BotControlCommand> {
        return try {
            val command = withTimeoutOrNull(timeMillis = REQUEST_TIMEOUT_MILLIS) {
                botControlRepository.getCommandStatus(
                    guildId = guildId,
                    commandId = commandId
                )
            }

            command?.let { commandStatus ->
                Resource.Success(data = commandStatus)
            } ?: Resource.Error(
                error = IllegalStateException("Command status request timed out")
            )
        } catch (cancellationException: CancellationException) {
            throw cancellationException
        } catch (exception: Exception) {
            Resource.Error(error = exception)
        }
    }

    private companion object {
        const val STATUS_INTERVAL_MILLIS = 2_000L
        const val REQUEST_TIMEOUT_MILLIS = 3_000L
        const val FINAL_CHECK_MARGIN_MILLIS = 4_000L
    }
}
