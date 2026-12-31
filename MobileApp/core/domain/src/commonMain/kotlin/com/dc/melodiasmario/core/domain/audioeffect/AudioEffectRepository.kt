package com.dc.melodiasmario.core.domain.audioeffect

import com.dc.melodiasmario.core.model.audioeffect.AudioEffectCommand
import com.dc.melodiasmario.core.model.audioeffect.AudioEffectsSnapshot
import com.dc.melodiasmario.core.model.botcontrol.BotControlCommand

/** Defines authorized audio-effect access independently of its data sources. */
interface AudioEffectRepository {
    /** Reads confirmed effects and guild-local preset metadata. */
    suspend fun getAudioEffects(guildId: String, page: Int, forceRefresh: Boolean = false): AudioEffectsSnapshot

    /** Accepts effect operations; preset saves use their dedicated operation. */
    suspend fun applyAudioEffects(guildId: String, commands: List<AudioEffectCommand>): BotControlCommand

    /** Persists a named draft without applying it to live playback. */
    suspend fun saveAudioEffectPreset(
        guildId: String,
        name: String,
        commands: List<AudioEffectCommand.Setting>,
        overwrite: Boolean
    ): BotControlCommand
}
