package com.dc.melodiasmario.core.data.currenttrack

import com.dc.melodiasmario.core.data.auth.AuthorizedSessionProvider
import com.dc.melodiasmario.core.domain.currenttrack.CurrentTrackRepository
import com.dc.melodiasmario.core.model.botcontrol.BotControlCommand
import com.dc.melodiasmario.core.model.currenttrack.PlaybackStatus
import com.dc.melodiasmario.core.model.currenttrack.RepeatMode
import com.dc.melodiasmario.core.network.currenttrack.CurrentTrackRemoteDataSource
import org.koin.core.annotation.Single

/**
 * Implements current track data access using the injected data sources.
 */
@Single(binds = [CurrentTrackRepository::class])
class CurrentTrackRepositoryImpl(
    private val currentTrackRemoteDataSource: CurrentTrackRemoteDataSource,
    private val authorizedSessionProvider: AuthorizedSessionProvider
) : CurrentTrackRepository {
    override suspend fun getVolume(guildId: String): Int? {
        val token = authorizedSessionProvider.getValidSession()
        return currentTrackRemoteDataSource.getVolume(accessToken = token, guildId = guildId)
    }

    override suspend fun setVolume(guildId: String, volumePercent: Int): BotControlCommand {
        val accessToken = authorizedSessionProvider.getValidSession()
        return currentTrackRemoteDataSource.setVolume(
            accessToken = accessToken,
            guildId = guildId,
            volumePercent = volumePercent
        )
    }

    override suspend fun seek(
        guildId: String,
        positionSeconds: Int,
        expectedPlaybackOperationId: String
    ): BotControlCommand {
        val accessToken = authorizedSessionProvider.getValidSession()
        return currentTrackRemoteDataSource.seek(
            accessToken = accessToken,
            guildId = guildId,
            positionSeconds = positionSeconds,
            expectedPlaybackOperationId = expectedPlaybackOperationId
        )
    }

    override suspend fun join(guildId: String): BotControlCommand {
        val accessToken = authorizedSessionProvider.getValidSession()
        return currentTrackRemoteDataSource.join(accessToken = accessToken, guildId = guildId)
    }

    override suspend fun getPlaybackStatus(guildId: String): PlaybackStatus {
        val accessToken = authorizedSessionProvider.getValidSession()
        return currentTrackRemoteDataSource.getPlaybackStatus(
            accessToken = accessToken,
            guildId = guildId
        )
    }

    override suspend fun nextTrack(guildId: String): BotControlCommand {
        val accessToken = authorizedSessionProvider.getValidSession()
        return currentTrackRemoteDataSource.nextTrack(
            accessToken = accessToken,
            guildId = guildId
        )
    }

    override suspend fun previousTrack(guildId: String): BotControlCommand {
        val accessToken = authorizedSessionProvider.getValidSession()
        return currentTrackRemoteDataSource.previousTrack(
            accessToken = accessToken,
            guildId = guildId
        )
    }

    override suspend fun play(guildId: String): BotControlCommand {
        val accessToken = authorizedSessionProvider.getValidSession()
        return currentTrackRemoteDataSource.play(accessToken = accessToken, guildId = guildId)
    }

    override suspend fun pause(guildId: String): BotControlCommand {
        val accessToken = authorizedSessionProvider.getValidSession()
        return currentTrackRemoteDataSource.pause(accessToken = accessToken, guildId = guildId)
    }

    override suspend fun setRepeatMode(guildId: String, repeatMode: RepeatMode) {
        val accessToken = authorizedSessionProvider.getValidSession()
        currentTrackRemoteDataSource.setRepeatMode(
            accessToken = accessToken,
            guildId = guildId,
            mode = repeatMode.toApiValue()
        )
    }

    private fun RepeatMode.toApiValue(): String = when (this) {
        RepeatMode.NONE -> "none"
        RepeatMode.ONE -> "one"
        RepeatMode.ALL -> "all"
    }
}
