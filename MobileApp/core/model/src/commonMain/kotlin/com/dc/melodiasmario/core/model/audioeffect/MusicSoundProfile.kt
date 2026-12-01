package com.dc.melodiasmario.core.model.audioeffect

/** Shared confirmed sound identity; Custom and Unknown describe state and are not applicable built-in presets. */
enum class MusicSoundProfile {
    /** Neutral confirmed sound. */
    Flat,
    /** Light built-in bass curve. */
    BassLight,
    /** Heavy built-in bass curve. */
    BassHeavy,
    /** Built-in Nightcore speed and pitch. */
    Nightcore,
    /** Available settings that do not match a built-in profile. */
    Custom,
    /** No confirmed sound settings. */
    Unknown
}
