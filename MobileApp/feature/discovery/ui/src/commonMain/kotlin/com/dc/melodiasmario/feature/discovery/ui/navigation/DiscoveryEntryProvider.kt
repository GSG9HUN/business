package com.dc.melodiasmario.feature.discovery.ui.navigation

import androidx.navigation3.runtime.EntryProviderScope
import com.dc.melodiasmario.core.common.navigation.AppRoute
import com.dc.melodiasmario.core.commonui.feedback.state.MToastHostState
import com.dc.melodiasmario.feature.discovery.ui.DiscoveryRoute

/** Binds the discovery destination to its guild, initial section and host navigation callbacks. */
fun EntryProviderScope<AppRoute>.discoveryEntry(
    onBack: () -> Unit,
    onServerSettingsClicked: (guildId: String) -> Unit,
    toastHostState: MToastHostState
) {
    entry<AppRoute.Discovery> { route ->
        DiscoveryRoute(
            guildId = route.guildId,
            favorites = route.favorites,
            onBack = onBack,
            onServerSettingsClicked = onServerSettingsClicked,
            toastHostState = toastHostState
        )
    }
}
