package com.dc.melodiasmario.core.model.serversettings

/** An absolute change to one guild preference. Server validation remains authoritative. */
sealed interface ServerSettingsChange {

    /** Controls whether the bot remains connected while idle. */
    data class Persistent(val enabled: Boolean) : ServerSettingsChange

    /** Controls automatic playback when the queue runs out. */
    data class Autoplay(val enabled: Boolean) : ServerSettingsChange

    /** Controls whether skipping a track requires a vote. */
    data class VoteSkip(val enabled: Boolean) : ServerSettingsChange

    /** Assigns the DJ role by Discord ID. A null ID clears the assignment. */
    data class DjRole(val roleId: String?) : ServerSettingsChange
}
