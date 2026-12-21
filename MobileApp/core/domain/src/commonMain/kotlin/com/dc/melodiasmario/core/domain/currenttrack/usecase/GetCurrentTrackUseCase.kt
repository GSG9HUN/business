package com.dc.melodiasmario.core.domain.currenttrack.usecase

import com.dc.melodiasmario.core.common.Resource
import com.dc.melodiasmario.core.domain.currenttrack.CurrentTrackRepository
import com.dc.melodiasmario.core.domain.guild.GuildRepository
import com.dc.melodiasmario.core.domain.queue.QueueRepository
import com.dc.melodiasmario.core.model.currenttrack.CurrentTrack
import com.dc.melodiasmario.core.model.playbackmonitor.RefreshTarget
import com.dc.melodiasmario.core.model.queue.Queue
import kotlin.coroutines.cancellation.CancellationException
import kotlinx.coroutines.async
import kotlinx.coroutines.coroutineScope
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.flow
import org.koin.core.annotation.Factory

/**
 * Exposes get current track as a domain operation.
 */
@Factory
class GetCurrentTrackUseCase(
    private val currentTrackRepository: CurrentTrackRepository,
    private val queueRepository: QueueRepository,
    private val guildRepository: GuildRepository
) {
    /** Reads the requested resources as one batch. A different guild always needs a new baseline. */
    operator fun invoke(
        guildId: String,
        targets: Set<RefreshTarget> = RefreshTarget.entries.toSet(),
        base: CurrentTrack? = null
    ): Flow<Resource<CurrentTrack>> = flow {
        emit(value = Resource.Loading)
        val previous = base?.takeIf { track -> track.guildId == guildId }

        val data = try {
            readBatch(
                guildId = guildId,
                resources = if (previous == null) RefreshTarget.entries.toSet() else targets,
                current = previous ?: CurrentTrack(guildId = guildId)
            )
        } catch (cancellationException: CancellationException) {
            throw cancellationException
        } catch (exception: Exception) {
            emit(value = Resource.Error(error = exception))
            return@flow
        }

        emit(value = Resource.Success(data = data))
    }

    private suspend fun readBatch(
        guildId: String,
        resources: Set<RefreshTarget>,
        current: CurrentTrack
    ): CurrentTrack = coroutineScope {
        val playbackRead = if (RefreshTarget.Playback in resources) {
            async { currentTrackRepository.getPlaybackStatus(guildId = guildId) }
        } else {
            null
        }
        val queueRead = if (RefreshTarget.Queue in resources) {
            async { queueRepository.getQueue(guildId = guildId) }
        } else {
            null
        }
        val guildRead = if (RefreshTarget.Guild in resources) {
            async { guildRepository.getSelectedGuild(guildId = guildId) }
        } else {
            null
        }

        val playback = playbackRead?.await()
        val volume = when {
            playback != null -> playback.volumePercent
            RefreshTarget.Volume in resources -> currentTrackRepository.getVolume(guildId = guildId)
            else -> current.volumePercent
        }
        val queue = queueRead?.await() ?: Queue(
            guildId = guildId,
            trackCount = current.queueTrackCount,
            tracks = current.queuedTracks,
            displayTracks = current.displayTracks
        )
        val guild = guildRead?.await()
        val updated = playback?.toCurrentTrack(queue = queue, guild = guild) ?: current

        updated.copy(
            volumePercent = volume,
            guildName = if (guildRead != null) guild?.name.orEmpty() else current.guildName,
            guildIconUrl = if (guildRead != null) guild?.iconUrl else current.guildIconUrl,
            guildBotStatus = if (guildRead != null) guild?.botStatus else current.guildBotStatus,
            queueTrackCount = queue.trackCount,
            queuedTracks = queue.tracks,
            displayTracks = queue.displayTracks
        )
    }
}
