package com.dc.melodiasmario.feature.serversettings.presentation

import com.dc.melodiasmario.core.model.serversettings.ServerSettingsChange

/** User and lifecycle intentions for guild music preferences. */
sealed interface ServerSettingsEvent {

    /** Loads the selected guild through the existing event pipeline. */
    data class LoadServerSettings(val guildId: String) : ServerSettingsEvent

    /** Retries a read without replaying a mutation. */
    data object Refresh : ServerSettingsEvent

    /** Submits one absolute preference update. */
    data class Change(val change: ServerSettingsChange) : ServerSettingsEvent

    /** Opens the role picker using the last confirmed guild role list. */
    data object SelectRole : ServerSettingsEvent

    /** Opens detailed read-only playback status. */
    data object ShowStatus : ServerSettingsEvent

    /** Dismisses the active sheet or dialog. */
    data object DismissDialog : ServerSettingsEvent

    /** Navigates to the previous destination. */
    data object BackClicked : ServerSettingsEvent
}
