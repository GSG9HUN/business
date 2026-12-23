package com.dc.melodiasmario.core.data.audioeffect

/** Identifies one page within an authenticated guild session. */
internal data class AudioEffectsReadKey(
    val generation: Long,
    val guildId: String,
    val page: Int
)
