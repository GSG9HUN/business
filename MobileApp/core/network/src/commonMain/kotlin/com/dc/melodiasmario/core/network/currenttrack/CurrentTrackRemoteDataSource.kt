package com.dc.melodiasmario.core.network.currenttrack

import com.dc.melodiasmario.core.model.botcontrol.BotControlCommand
import com.dc.melodiasmario.core.model.currenttrack.PlaybackStatus

/**
 * Defines remote current track data operations.
 */
interface CurrentTrackRemoteDataSource {
    /** Reads the last confirmed output or null for an uninitialized player. */
    suspend fun getVolume(accessToken: String, guildId: String): Int?

    /** Accepts an absolute server volume in the inclusive range 0-200 percent. */
    suspend fun setVolume(accessToken: String, guildId: String, volumePercent: Int): BotControlCommand

    /** Requests an absolute seek fenced to the supplied playback attempt. */
    suspend fun seek(
        accessToken: String,
        guildId: String,
        positionSeconds: Int,
        expectedPlaybackOperationId: String
    ): BotControlCommand

    /**
     * Requests joining the user's voice channel.
     */
    suspend fun join(accessToken: String, guildId: String): BotControlCommand

    /**
     * Retrieves the guild playback status and current track.
     */
    suspend fun getPlaybackStatus(accessToken: String, guildId: String): PlaybackStatus

    /**
     * Requests advancing to the next queued track.
     */
    suspend fun nextTrack(accessToken: String, guildId: String): BotControlCommand

    /**
     * Requests playing the previous track.
     */
    suspend fun previousTrack(accessToken: String, guildId: String): BotControlCommand

    /**
     * Requests resuming guild playback.
     */
    suspend fun play(accessToken: String, guildId: String): BotControlCommand

    /**
     * Requests pausing guild playback.
     */
    suspend fun pause(accessToken: String, guildId: String): BotControlCommand

    /**
     * Requests updating the playback repeat mode.
     */
    suspend fun setRepeatMode(accessToken: String, guildId: String, mode: String)
}
