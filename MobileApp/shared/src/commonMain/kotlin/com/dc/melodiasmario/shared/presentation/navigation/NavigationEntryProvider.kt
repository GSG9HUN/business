package com.dc.melodiasmario.shared.presentation.navigation

import androidx.compose.runtime.snapshots.SnapshotStateList
import androidx.navigation3.runtime.NavEntry
import androidx.navigation3.runtime.entryProvider
import com.dc.melodiasmario.core.common.navigation.AppRoute
import com.dc.melodiasmario.core.commonui.feedback.state.MToastHostState
import com.dc.melodiasmario.feature.audioeffect.ui.navigation.audioEffectEntry
import com.dc.melodiasmario.feature.currenttrack.presentation.navigation.currentTrackEntry
import com.dc.melodiasmario.feature.discovery.ui.DiscoveryRoute
import com.dc.melodiasmario.feature.guild.presentation.navigation.guildSelectorEntry
import com.dc.melodiasmario.feature.login.presentation.navigation.loginEntry
import com.dc.melodiasmario.feature.playlist.presentation.navigation.playlistsEntry
import com.dc.melodiasmario.feature.playlisttrack.presentation.navigation.playlistTrackEntry
import com.dc.melodiasmario.feature.profile.presentation.navigation.profileEntry
import com.dc.melodiasmario.feature.queue.presentation.navigation.queueEntry
import com.dc.melodiasmario.feature.removesong.presentation.navigation.removeSongEntry
import com.dc.melodiasmario.feature.serversettings.ui.ServerSettingsRoute
import com.dc.melodiasmario.feature.settings.presentation.navigation.settingsEntry

/**
 * Builds the route-to-entry mapping and connects destination callbacks to the shared back stack.
 */
fun navigationEntryProvider(
    backStack: SnapshotStateList<AppRoute>,
    toastHostState: MToastHostState
): (route: AppRoute) -> NavEntry<AppRoute> = entryProvider {
    loginEntry(
        toastHostState = toastHostState,
        onLoginSuccess = {
            backStack.replaceAll(route = AppRoute.GuildSelector)
        }
    )

    guildSelectorEntry(
        onAvatarClicked = {
            backStack.navigate(route = AppRoute.MyProfile)
        },
        onGuildClicked = { guildId ->
            backStack.navigate(route = AppRoute.Playlists(guildId = guildId))
        }
    )

    playlistsEntry(
        toastHostState = toastHostState,
        onPlaylistClicked = { route, playlistId ->
            backStack.navigate(
                route = AppRoute.PlaylistTrack(
                    guildId = route.guildId,
                    playlistId = playlistId
                )
            )
        }
    )

    profileEntry(
        onBack = {
            backStack.goBack()
        },
        logout = {
            backStack.replaceAll(route = AppRoute.Login)
        },
        toastHostState = toastHostState
    )

    queueEntry(
        onGuildClicked = { backStack.replaceAll(route = AppRoute.GuildSelector) },
        toastHostState = toastHostState
    )

    audioEffectEntry(
        onBack = { backStack.goBack() },
        onServerSettingsClicked = { guildId -> backStack.navigate(route = AppRoute.ServerSettings(guildId = guildId)) },
        toastHostState = toastHostState
    )

    entry<AppRoute.ServerSettings> { route ->
        ServerSettingsRoute(
            guildId = route.guildId,
            onBack = { backStack.goBack() },
            toastHostState = toastHostState
        )
    }

    entry<AppRoute.Discovery> { route ->
        DiscoveryRoute(
            guildId = route.guildId,
            favorites = route.favorites,
            onBack = { backStack.goBack() },
            onServerSettingsClicked = { guildId ->
                backStack.navigate(route = AppRoute.ServerSettings(guildId = guildId))
            },
            toastHostState = toastHostState
        )
    }

    currentTrackEntry(
        onGuildClicked = {
            backStack.replaceAll(route = AppRoute.GuildSelector)
        },
        onProfileClicked = {
            backStack.navigate(route = AppRoute.MyProfile)
        },
        onServerSettingsClicked = { guildId -> backStack.navigate(route = AppRoute.ServerSettings(guildId = guildId)) },
        onDiscoveryClicked = { guildId, favorites -> backStack.navigate(route = AppRoute.Discovery(guildId = guildId, favorites = favorites)) },
        onAudioEffectClicked = { guildId ->
            backStack.navigate(route = AppRoute.AudioEffect(guildId = guildId))
        },
        toastHostState = toastHostState
    )

    playlistTrackEntry(
        onBack = { backStack.goBack() },
        toastHostState = toastHostState
    )

    removeSongEntry()

    settingsEntry()
}
