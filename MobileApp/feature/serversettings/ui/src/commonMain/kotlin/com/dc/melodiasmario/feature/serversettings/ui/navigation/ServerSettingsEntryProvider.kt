package com.dc.melodiasmario.feature.serversettings.ui.navigation

import androidx.navigation3.runtime.EntryProviderScope
import com.dc.melodiasmario.core.common.navigation.AppRoute
import com.dc.melodiasmario.core.commonui.feedback.state.MToastHostState
import com.dc.melodiasmario.feature.serversettings.ui.ServerSettingsRoute

/** Connects the guild settings destination to the host's back stack and toast host. */
fun EntryProviderScope<AppRoute>.serverSettingsEntry(onBack: () -> Unit, toastHostState: MToastHostState) {
    entry<AppRoute.ServerSettings> { route ->
        ServerSettingsRoute(
            guildId = route.guildId,
            onBack = onBack,
            toastHostState = toastHostState
        )
    }
}
