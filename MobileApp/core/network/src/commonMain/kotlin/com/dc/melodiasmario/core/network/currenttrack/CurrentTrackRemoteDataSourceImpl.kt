package com.dc.melodiasmario.core.network.currenttrack

import com.dc.melodiasmario.core.model.botcontrol.BotControlCommand
import com.dc.melodiasmario.core.model.currenttrack.PlaybackStatus
import org.koin.core.annotation.Single

/**
 * Adapts remote current track responses to domain-facing data.
 */
@Single(binds = [CurrentTrackRemoteDataSource::class])
class CurrentTrackRemoteDataSourceImpl(
    private val currentTrackApiService: CurrentTrackApiService
) : CurrentTrackRemoteDataSource {
    override suspend fun getVolume(accessToken: String, guildId: String): Int? {
        return currentTrackApiService.getVolume(accessToken = accessToken, guildId = guildId).volumePercent
    }

    override suspend fun setVolume(accessToken: String, guildId: String, volumePercent: Int): BotControlCommand {
        return currentTrackApiService.setVolume(accessToken = accessToken, guildId = guildId, volumePercent = volumePercent)
            .toDomain()
    }

    override suspend fun seek(
        accessToken: String,
        guildId: String,
        positionSeconds: Int,
        expectedPlaybackOperationId: String
    ): BotControlCommand {
        return currentTrackApiService.seek(
            accessToken = accessToken,
            guildId = guildId,
            positionSeconds = positionSeconds,
            expectedPlaybackOperationId = expectedPlaybackOperationId
        )
            .toDomain()
    }

    override suspend fun join(accessToken: String, guildId: String): BotControlCommand {
        return currentTrackApiService.join(accessToken = accessToken, guildId = guildId).toDomain()
    }

    override suspend fun getPlaybackStatus(
        accessToken: String,
        guildId: String
    ): PlaybackStatus {
        return currentTrackApiService.getPlaybackStatus(
            accessToken = accessToken,
            guildId = guildId
        )
            .toDomain()
    }

    override suspend fun nextTrack(accessToken: String, guildId: String): BotControlCommand {
        return currentTrackApiService.nextTrack(accessToken = accessToken, guildId = guildId)
            .toDomain()
    }

    override suspend fun previousTrack(accessToken: String, guildId: String): BotControlCommand {
        return currentTrackApiService.previousTrack(accessToken = accessToken, guildId = guildId)
            .toDomain()
    }

    override suspend fun play(accessToken: String, guildId: String): BotControlCommand {
        return currentTrackApiService.play(accessToken = accessToken, guildId = guildId)
            .toDomain()
    }

    override suspend fun pause(accessToken: String, guildId: String): BotControlCommand {
        return currentTrackApiService.pause(accessToken = accessToken, guildId = guildId)
            .toDomain()
    }

    override suspend fun setRepeatMode(accessToken: String, guildId: String, mode: String) {
        return currentTrackApiService.setRepeatMode(
            accessToken = accessToken,
            guildId = guildId,
            mode = mode
        )
    }
}
