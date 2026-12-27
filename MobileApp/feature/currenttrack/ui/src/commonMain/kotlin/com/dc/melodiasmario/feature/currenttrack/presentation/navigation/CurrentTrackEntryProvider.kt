package com.dc.melodiasmario.feature.currenttrack.presentation.navigation

import androidx.navigation3.runtime.EntryProviderScope
import com.dc.melodiasmario.core.common.navigation.AppRoute
import com.dc.melodiasmario.core.commonui.feedback.state.MToastHostState
import com.dc.melodiasmario.feature.currenttrack.ui.CurrentTrackRoute

/**
 * Registers the current track destination and its navigation callbacks.
 */
fun EntryProviderScope<AppRoute>.currentTrackEntry(
    onGuildClicked: () -> Unit,
    onProfileClicked: () -> Unit,
    onAudioEffectClicked: (guildId: String) -> Unit,
    onDiscoveryClicked: (guildId: String, favorites: Boolean) -> Unit,
    onServerSettingsClicked: (guildId: String) -> Unit,
    toastHostState: MToastHostState
) {
    entry<AppRoute.CurrentTrack> { route ->
        CurrentTrackRoute(
            guildId = route.guildId,
            onGuildClicked = onGuildClicked,
            onProfileClicked = onProfileClicked,
            onAudioEffectClicked = onAudioEffectClicked,
            onDiscoveryClicked = onDiscoveryClicked,
            onServerSettingsClicked = onServerSettingsClicked,
            toastHostState = toastHostState
        )
    }
}
