package com.dc.melodiasmario.core.domain.musicstatus.usecase

import com.dc.melodiasmario.core.common.Resource
import com.dc.melodiasmario.core.domain.audioeffect.AudioEffectRepository
import com.dc.melodiasmario.core.domain.serversettings.ServerSettingsRepository
import com.dc.melodiasmario.core.model.musicstatus.MusicStatus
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

    /** Emits success only when both reads succeed and sound is available; failures never expose partial data. */
    operator fun invoke(guildId: String): Flow<Resource<MusicStatus>> = flow {
        emit(value = Resource.Loading)
        val musicStatus = try {
            val serverSettings = serverSettingsRepository.getServerSettings(guildId = guildId)
            val audioSettings = checkNotNull(
                value = audioEffectRepository.getAudioEffects(guildId = guildId, page = 1).settings
            ) {
                "Confirmed audio settings are unavailable"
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
