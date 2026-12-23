package com.dc.melodiasmario.core.domain.musicstatus.usecase

import com.dc.melodiasmario.core.common.Resource
import com.dc.melodiasmario.core.domain.audioeffect.AudioEffectRepository
import com.dc.melodiasmario.core.domain.serversettings.ServerSettingsRepository
import com.dc.melodiasmario.core.model.musicstatus.MusicStatus
import com.dc.melodiasmario.core.model.musicstatus.MusicStatusPart
import kotlin.coroutines.cancellation.CancellationException
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.flow
import org.koin.core.annotation.Factory

/** Reads complete confirmed status without applying filters or changing guild preferences. */
@Factory
class GetMusicStatusUseCase(
    private val serverSettingsRepository: ServerSettingsRepository,
    private val audioEffectRepository: AudioEffectRepository
) {

    /** Reuses unchanged parts from the caller's current guild. A missing baseline requires both reads. */
    operator fun invoke(
        guildId: String,
        parts: Set<MusicStatusPart> = MusicStatusPart.entries.toSet(),
        previous: MusicStatus? = null
    ): Flow<Resource<MusicStatus>> = flow {
        emit(value = Resource.Loading)

        val musicStatus = try {
            val serverSettings = if (previous == null || MusicStatusPart.ServerSettings in parts) {
                serverSettingsRepository.getServerSettings(guildId = guildId)
            } else {
                previous.serverSettings
            }

            val audioSettings = if (previous == null || MusicStatusPart.AudioEffects in parts) {
                checkNotNull(value = audioEffectRepository.getAudioEffects(guildId = guildId, page = 1).settings) {
                    "Confirmed audio settings are unavailable"
                }
            } else {
                previous.audioSettings
            }

            MusicStatus(serverSettings = serverSettings, audioSettings = audioSettings)
        } catch (cancellationException: CancellationException) {
            throw cancellationException
        } catch (exception: Exception) {
            emit(value = Resource.Error(error = exception))
            return@flow
        }
        emit(value = Resource.Success(data = musicStatus))
    }
}
