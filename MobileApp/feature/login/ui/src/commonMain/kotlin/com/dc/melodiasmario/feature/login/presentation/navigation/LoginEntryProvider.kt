package com.dc.melodiasmario.feature.login.presentation.navigation

import androidx.navigation3.runtime.EntryProviderScope
import com.dc.melodiasmario.core.common.navigation.AppRoute
import com.dc.melodiasmario.core.commonui.feedback.state.MToastHostState
import com.dc.melodiasmario.feature.login.ui.LoginRoute

/**
 * Registers the login destination and its navigation callbacks.
 * @param toastHostState Shared host for login feedback messages.
 */
fun EntryProviderScope<AppRoute>.loginEntry(
    onLoginSuccess: () -> Unit,
    toastHostState: MToastHostState
) {
    entry<AppRoute.Login> {
        LoginRoute(
            onLoginSuccess = onLoginSuccess,
            toastHostState = toastHostState
        )
    }
}
