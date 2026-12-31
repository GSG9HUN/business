package com.dc.melodiasmario.shared.presentation.navigation.components

import androidx.compose.foundation.shape.CircleShape
import androidx.compose.material3.MaterialTheme
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import com.dc.melodiasmario.core.commonui.components.MTopBar
import com.dc.melodiasmario.core.commonui.designsystem.components.button.MBackButton
import com.dc.melodiasmario.core.commonui.designsystem.components.button.MInfoButton
import com.dc.melodiasmario.core.commonui.designsystem.components.button.MMoreButton
import com.dc.melodiasmario.core.commonui.designsystem.components.button.MRefreshButton
import com.dc.melodiasmario.core.commonui.designsystem.components.button.MSearchButton
import com.dc.melodiasmario.core.commonui.designsystem.components.button.MServerSettingsButton
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MAvatar
import com.dc.melodiasmario.core.commonui.topbar.TopBarAction
import com.dc.melodiasmario.core.commonui.topbar.TopBarConfig
import com.dc.melodiasmario.core.commonui.topbar.TopBarNavigationIcon

/**
 * Renders navigation top bar from the supplied parameters and forwards interaction callbacks.
 */
@Composable
fun NavigationTopBar(modifier: Modifier = Modifier, config: TopBarConfig) {
    MTopBar(
        modifier = modifier,
        title = config.title,
        subTitle = config.subTitle,
        isSubtitleLoading = config.isSubtitleLoading,
        navigationIcon = {
            when (val icon = config.navigationIcon) {
                null -> Unit

                is TopBarNavigationIcon.Back -> {
                    MBackButton(
                        onClick = icon.onClick,
                        contentDescription = icon.contentDescription
                    )
                }

                is TopBarNavigationIcon.Avatar -> {
                    MAvatar(
                        name = icon.name,
                        imageUrl = icon.imageUrl,
                        shape = CircleShape,
                        size = 44.dp,
                        backgroundColor = MaterialTheme.colorScheme.primary,
                        contentColor = MaterialTheme.colorScheme.onPrimary,
                        avatarOnClick = icon.onClick
                    )
                }
            }
        },
        actions = {
            config.actions.forEach { action ->
                when (action) {
                    is TopBarAction.Info -> MInfoButton(onClick = action.onClick, contentDescription = action.contentDescription)

                    is TopBarAction.Settings -> MServerSettingsButton(
                        onClick = action.onClick,
                        contentDescription = action.contentDescription
                    )

                    is TopBarAction.Search -> MSearchButton(
                        onClick = action.onClick,
                        contentDescription = action.contentDescription
                    )

                    is TopBarAction.Refresh -> MRefreshButton(
                        onClick = action.onClick,
                        contentDescription = action.contentDescription
                    )

                    is TopBarAction.More -> {
                        MMoreButton(
                            onClick = action.onClick,
                            contentDescription = action.contentDescription
                        )
                    }

                    is TopBarAction.Profile -> MAvatar(
                        name = action.name,
                        imageUrl = action.imageUrl,
                        shape = CircleShape,
                        size = 36.dp,
                        backgroundColor = MaterialTheme.colorScheme.primary,
                        contentColor = MaterialTheme.colorScheme.onPrimary,
                        contentDescription = action.contentDescription,
                        avatarOnClick = action.onClick
                    )
                }
            }
        }
    )
}
