package com.dc.melodiasmario.feature.guild.ui

import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.lifecycle.compose.LifecycleStartEffect
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.dc.melodiasmario.core.domain.auth.platform.ExternalUrlOpener
import com.dc.melodiasmario.feature.guild.presentation.GuildSelectorEffect
import com.dc.melodiasmario.feature.guild.presentation.GuildSelectorEvent
import com.dc.melodiasmario.feature.guild.presentation.GuildSelectorViewModel
import kotlinx.coroutines.CancellationException
import org.koin.compose.koinInject
import org.koin.compose.viewmodel.koinViewModel

/**
 * Connects guild selector presentation state and effects
 * to its screen callbacks.
 */
@Composable
fun GuildSelectorRoute(
    modifier: Modifier = Modifier,
    guildSelectorViewModel: GuildSelectorViewModel = koinViewModel(),
    onGuildClicked: (guildId: String) -> Unit = {},
    onAvatarClicked: () -> Unit = {},
    externalUrlOpener: ExternalUrlOpener = koinInject()
) {
    val uiState by guildSelectorViewModel.uiState.collectAsStateWithLifecycle()
    var inviteOpenFailed by remember { mutableStateOf(value = false) }

    LaunchedEffect(key1 = guildSelectorViewModel) {
        guildSelectorViewModel.onEvent(event = GuildSelectorEvent.GetGuilds)
        guildSelectorViewModel.onEvent(event = GuildSelectorEvent.GetCurrentUser)
    }

    LaunchedEffect(key1 = guildSelectorViewModel) {
        guildSelectorViewModel.effect.collect { effect ->
            when (effect) {
                is GuildSelectorEffect.NavigateToPlaylists -> { onGuildClicked(effect.guildId) }

                GuildSelectorEffect.NavigateToProfile -> { onAvatarClicked() }

                GuildSelectorEffect.OpenBotInvite -> {
                    inviteOpenFailed = false

                    try {
                        externalUrlOpener.openUrl(url = DiscordBotInvite.URL)
                    } catch (exception: CancellationException) {
                        throw exception
                    } catch (_: Exception) {
                        inviteOpenFailed = true
                    }
                }
            }
        }
    }

    LifecycleStartEffect(key1 = guildSelectorViewModel) {
        guildSelectorViewModel.setScreenVisible(visible = true)

        onStopOrDispose {
            guildSelectorViewModel.setScreenVisible(visible = false)
        }
    }

    GuildSelectorScreen(
        modifier = modifier,
        uiState = uiState,
        inviteOpenFailed = inviteOpenFailed,
        onEvent = guildSelectorViewModel::onEvent
    )
}
