package com.dc.melodiasmario.core.commonui.music.state

import com.dc.melodiasmario.core.commonui.music.model.MMusicStatusDetail

/** Prepared presentation data for the music information sheet; contains no backend settings or requests. */
data class MMusicStatusSheetState(
    /** Displayed guild label. */
    val guildName: String,
    /** Whether playback updates are currently connected. */
    val isConnected: Boolean,
    /** Already localized, ordered facts. */
    val details: List<MMusicStatusDetail>,
    /** Whether the refresh action is waiting on a read. */
    val isRefreshing: Boolean = false,
    /** Whether the complete status is being loaded; no fact rows are displayed. */
    val isLoading: Boolean = false,
    /** Localized read failure shown instead of facts, or null when no failure is displayed. */
    val errorMessage: String? = null
)
