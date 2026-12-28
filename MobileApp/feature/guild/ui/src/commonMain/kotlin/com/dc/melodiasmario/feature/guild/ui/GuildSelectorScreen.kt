package com.dc.melodiasmario.feature.guild.ui

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material3.HorizontalDivider
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.tooling.preview.Preview
import androidx.compose.ui.unit.dp
import com.dc.melodiasmario.core.commonui.components.MErrorScreen
import com.dc.melodiasmario.core.commonui.components.MLoadingScreen
import com.dc.melodiasmario.core.commonui.designsystem.components.input.MSearchBar
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioTheme
import com.dc.melodiasmario.core.commonui.designsystem.theme.MmBackgroundPreviewColor
import com.dc.melodiasmario.core.commonui.topbar.SetTopBarConfig
import com.dc.melodiasmario.core.commonui.topbar.TopBarAction
import com.dc.melodiasmario.core.commonui.topbar.TopBarConfig
import com.dc.melodiasmario.core.commonui.topbar.TopBarNavigationIcon
import com.dc.melodiasmario.core.model.currentuser.CurrentUser
import com.dc.melodiasmario.core.model.guild.BotStatus
import com.dc.melodiasmario.core.model.guild.Guild
import com.dc.melodiasmario.core.model.guild.GuildAccessLevel
import com.dc.melodiasmario.feature.guild.generated.resources.Res
import com.dc.melodiasmario.feature.guild.generated.resources.guild_available_count
import com.dc.melodiasmario.feature.guild.generated.resources.guild_empty_message
import com.dc.melodiasmario.feature.guild.generated.resources.guild_placeholder_title
import com.dc.melodiasmario.feature.guild.generated.resources.guild_refresh_content_description
import com.dc.melodiasmario.feature.guild.generated.resources.guild_search_placeholder
import com.dc.melodiasmario.feature.guild.generated.resources.guild_select_title
import com.dc.melodiasmario.feature.guild.presentation.GuildSelectorEvent
import com.dc.melodiasmario.feature.guild.presentation.GuildSelectorUiState
import com.dc.melodiasmario.feature.guild.ui.components.GuildInviteButton
import com.dc.melodiasmario.feature.guild.ui.components.GuildListItem
import com.dc.melodiasmario.feature.guild.ui.components.GuildSelectorPlaceholder
import org.jetbrains.compose.resources.stringResource

/**
 * Renders guild selector screen from the supplied parameters and forwards interaction callbacks.
 */
@Composable
fun GuildSelectorScreen(
    modifier: Modifier = Modifier,
    uiState: GuildSelectorUiState,
    inviteOpenFailed: Boolean = false,
    onEvent: (guildSelectorEvent: GuildSelectorEvent) -> Unit = {}
) {
    val guilds = uiState.filteredGuilds

    SetTopBarConfig(
        config = TopBarConfig(
            title = stringResource(resource = Res.string.guild_select_title),
            subTitle = stringResource(resource = Res.string.guild_available_count, formatArgs = arrayOf<Any>(guilds.size)),
            navigationIcon = TopBarNavigationIcon.Avatar(
                name = uiState.currentUser.displayName,
                imageUrl = uiState.currentUser.avatarUrl,
                onClick = { onEvent(GuildSelectorEvent.AvatarClicked) }
            ),
            actions = listOf(
                TopBarAction.Refresh(
                    onClick = { onEvent(GuildSelectorEvent.RefreshClicked) },
                    contentDescription = stringResource(resource = Res.string.guild_refresh_content_description)
                )
            )
        )
    )

    Column(
        modifier = modifier.fillMaxSize(),
        horizontalAlignment = Alignment.Start
    ) {

        HorizontalDivider()
        MSearchBar(
            query = uiState.searchQuery,
            onQueryChange = { searchQuery -> onEvent(GuildSelectorEvent.SearchQueryChanged(query = searchQuery)) },
            placeholder = stringResource(resource = Res.string.guild_search_placeholder),
            modifier = Modifier.padding(horizontal = 12.dp, vertical = 16.dp)
        )

        GuildInviteButton(
            modifier = Modifier.padding(
                start = 12.dp,
                end = 12.dp,
                bottom = 16.dp
            ),
            openFailed = inviteOpenFailed,
            onClick = { onEvent(GuildSelectorEvent.InviteBotClicked) }
        )

        when {
            uiState.isLoading -> MLoadingScreen(
                modifier = Modifier.fillMaxWidth()
                    .weight(weight = 1f)
            )

            uiState.errorMessage != null -> MErrorScreen(
                modifier = Modifier.fillMaxWidth()
                    .weight(weight = 1f),
                errorMessage = requireNotNull(value = uiState.errorMessage),
                onClick = { onEvent(GuildSelectorEvent.RefreshClicked) }
            )

            guilds.isEmpty() -> GuildSelectorPlaceholder(
                title = stringResource(resource = Res.string.guild_placeholder_title),
                contentText = stringResource(resource = Res.string.guild_empty_message)
            )

            else -> LazyColumn(
                modifier = Modifier.fillMaxWidth()
                    .weight(weight = 1f),
                contentPadding = PaddingValues(start = 12.dp, top = 0.dp, end = 12.dp, bottom = 12.dp),
                verticalArrangement = Arrangement.spacedBy(space = 5.dp)
            ) {
                items(items = guilds) { guild ->
                    GuildListItem(
                        guild = guild,
                        onClick = { onEvent(GuildSelectorEvent.GuildClicked(guildId = guild.id)) }
                    )
                }
            }
        }
    }
}

@Preview(showBackground = true, backgroundColor = MmBackgroundPreviewColor)
@Composable
private fun GuildSelectorScreenEmptyListPreview() {
    MelodiasMarioTheme {
        GuildSelectorScreen(
            uiState = previewUiState()
        )
    }
}

@Preview(showBackground = true, backgroundColor = MmBackgroundPreviewColor)
@Composable
private fun GuildSelectorScreenIsLoadingPreview() {
    MelodiasMarioTheme {
        GuildSelectorScreen(
            uiState = previewUiState(isLoading = true)
        )
    }
}

@Preview(showBackground = true, backgroundColor = MmBackgroundPreviewColor)
@Composable
private fun GuildSelectorScreenPreview() {
    MelodiasMarioTheme {
        GuildSelectorScreen(
            uiState = previewUiState(
                guilds = listOf(guild),
                filteredGuilds = listOf(guild)
            )
        )
    }
}

private fun previewUiState(
    guilds: List<Guild> = emptyList(),
    filteredGuilds: List<Guild> = guilds,
    isLoading: Boolean = false
): GuildSelectorUiState = GuildSelectorUiState(
    currentUser = CurrentUser(
        id = "1234567890",
        displayName = "John Doe",
        avatarUrl = "https://example.com/avatar.jpg",
        username = "johndoe"
    ),
    guilds = guilds,
    filteredGuilds = filteredGuilds,
    isLoading = isLoading
)

private val guild = Guild(
    id = "1309813939563003966",
    name = "Business business",
    iconUrl = "https://cdn.discordapp.com/icons/1309813939563003966/6efd05e8cd412d4defb7d59941a3a512.webp?size=128",
    accessLevel = GuildAccessLevel.Admin,
    botStatus = BotStatus(
        isConnectedToVoice = false,
        connectedVoiceChannelName = null,
        connectedVoiceUserCount = 0
    )
)
