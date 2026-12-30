package com.dc.melodiasmario.feature.discovery.ui

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.LazyListState
import androidx.compose.foundation.lazy.itemsIndexed
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.LocalContentColor
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.SecondaryTabRow
import androidx.compose.material3.Tab
import androidx.compose.runtime.Composable
import androidx.compose.runtime.key
import androidx.compose.runtime.remember
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.tooling.preview.Preview
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.dc.melodiasmario.core.commonui.components.MCompactPlayer
import com.dc.melodiasmario.core.commonui.components.MErrorScreen
import com.dc.melodiasmario.core.commonui.components.MLoadingScreen
import com.dc.melodiasmario.core.commonui.components.MTrackRow
import com.dc.melodiasmario.core.commonui.designsystem.components.button.MQueueRemoveButton
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MText
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.Res as HeaderRes
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_title
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.server_settings_content_description
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioTheme
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioThemeMode
import com.dc.melodiasmario.core.commonui.music.components.MMusicStatusSheet
import com.dc.melodiasmario.core.commonui.music.mapper.musicStatusSheetState
import com.dc.melodiasmario.core.commonui.topbar.SetTopBarConfig
import com.dc.melodiasmario.core.commonui.topbar.TopBarAction
import com.dc.melodiasmario.core.commonui.topbar.TopBarConfig
import com.dc.melodiasmario.core.commonui.topbar.TopBarNavigationIcon
import com.dc.melodiasmario.core.model.discovery.DiscoveryPage
import com.dc.melodiasmario.core.model.discovery.DiscoverySection
import com.dc.melodiasmario.core.model.discovery.DiscoveryTrack
import com.dc.melodiasmario.feature.discovery.generated.resources.Res
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_add_track
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_back
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_collection
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_empty_favorites
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_empty_lyrics
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_empty_recommendations
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_error
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_favorites
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_for_you
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_lyrics
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_more
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_no_track
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_recommendations
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_remove_track
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_skip
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_title
import com.dc.melodiasmario.feature.discovery.generated.resources.ic_discovery_next
import com.dc.melodiasmario.feature.discovery.generated.resources.ic_discovery_plus
import com.dc.melodiasmario.feature.discovery.presentation.DiscoveryEvent
import com.dc.melodiasmario.feature.discovery.presentation.DiscoveryUiState
import com.dc.melodiasmario.feature.discovery.presentation.RecommendationBannerUiState
import com.dc.melodiasmario.feature.discovery.ui.components.AutoplayNavigationRow
import com.dc.melodiasmario.feature.discovery.ui.components.DiscoveryIntro
import com.dc.melodiasmario.feature.discovery.ui.components.DiscoverySectionHeader
import com.dc.melodiasmario.feature.discovery.ui.components.RecommendationBanner
import com.dc.melodiasmario.feature.discovery.ui.components.SynchronizedLyrics
import org.jetbrains.compose.resources.painterResource
import org.jetbrains.compose.resources.stringResource

/** Starts each list at the top and follows the current line when synchronized lyrics are available. */
@Composable
fun DiscoveryScreen(
    uiState: DiscoveryUiState,
    onEvent: (event: DiscoveryEvent) -> Unit,
    modifier: Modifier = Modifier
) {
    val currentTrack = uiState.currentTrack
    val recommendationBannerUiState = uiState.recommendationBanner
    val sections = listOf(DiscoverySection.Recommendations, DiscoverySection.Favorites, DiscoverySection.Lyrics)
    val labels = listOf(
        stringResource(resource = Res.string.discovery_recommendations),
        stringResource(resource = Res.string.discovery_favorites),
        stringResource(resource = Res.string.discovery_lyrics)
    )

    SetTopBarConfig(
        config = TopBarConfig(
            title = stringResource(resource = Res.string.discovery_title),
            subTitle = currentTrack?.let { playback ->
                listOfNotNull(
                    playback.guildName.takeIf { guildName -> guildName.isNotBlank() },
                    playback.guildBotStatus?.connectedVoiceChannelName?.takeIf { channelName -> channelName.isNotBlank() }
                ).joinToString(separator = " · ").takeIf { subtitle -> subtitle.isNotBlank() }
            },
            actions = listOf(
                TopBarAction.Info(
                    onClick = { onEvent(DiscoveryEvent.MusicStatusClicked) },
                    contentDescription = stringResource(resource = HeaderRes.string.music_status_title)
                ),
                TopBarAction.Settings(
                    onClick = { onEvent(DiscoveryEvent.ServerSettingsClicked) },
                    contentDescription = stringResource(resource = HeaderRes.string.server_settings_content_description)
                )
            ),
            navigationIcon = TopBarNavigationIcon.Back(
                onClick = { onEvent(DiscoveryEvent.BackClicked) },
                contentDescription = stringResource(resource = Res.string.discovery_back)
            )
        )
    )

    Column(modifier = modifier.fillMaxSize()) {
        MCompactPlayer(
            title = currentTrack?.currentTrack?.title ?: stringResource(resource = Res.string.discovery_no_track),
            subtitle = listOfNotNull(
                currentTrack?.currentTrack?.artist?.takeIf { artistName -> artistName.isNotBlank() },
                currentTrack?.guildBotStatus?.connectedVoiceChannelName?.takeIf { channelName -> channelName.isNotBlank() }
            ).joinToString(separator = " · "),
            isPlaying = currentTrack?.isPlaying == true,
            onPlayPause = { onEvent(DiscoveryEvent.PlayPause) },
            imageUrl = currentTrack?.currentTrack?.thumbnailUrl,
            modifier = Modifier.fillMaxWidth().padding(all = 16.dp),
            playPauseEnabled = uiState.canControlPlayback,
            trailingContent = {
                IconButton(
                    onClick = { onEvent(DiscoveryEvent.Skip) },
                    enabled = uiState.canControlPlayback
                ) {
                    Icon(
                        painter = painterResource(resource = Res.drawable.ic_discovery_next),
                        contentDescription = stringResource(resource = Res.string.discovery_skip)
                    )
                }

            }
        )
        DiscoveryIntro(modifier = Modifier.padding(horizontal = 18.dp, vertical = 10.dp))
        SecondaryTabRow(
            selectedTabIndex = sections.indexOf(element = uiState.section),
            containerColor = MaterialTheme.colorScheme.background,
            contentColor = MaterialTheme.colorScheme.onSurface
        ) {
            sections.forEachIndexed { index, section ->
                Tab(
                    selected = uiState.section == section,
                    onClick = { onEvent(DiscoveryEvent.SelectSection(section = section)) },
                    selectedContentColor = MaterialTheme.colorScheme.onSurface,
                    unselectedContentColor = MaterialTheme.colorScheme.onSurfaceVariant,
                    text = {
                        MText(
                            textAlign = TextAlign.Start,
                            color = LocalContentColor.current,
                            text = labels[index],
                            fontSize = 10.sp,
                            fontWeight = if (uiState.section == section) FontWeight.SemiBold else FontWeight.Normal
                        )
                    }
                )
            }
        }
        val lyricsPlayback = uiState.lyricsPlayback
        val track = currentTrack?.currentTrack

        if (uiState.section == DiscoverySection.Lyrics
            && uiState.content.lines.isNotEmpty()
            && lyricsPlayback != null
            && track != null) {
            key(track.id, track.playbackOperationId) {
                SynchronizedLyrics(
                    lines = uiState.content.lines,
                    lyricsPlayback = lyricsPlayback,
                    track = track,
                    canControlPlayback = uiState.canControlPlayback,
                    onEvent = onEvent,
                    modifier = Modifier.fillMaxSize()
                )
            }

            return@Column
        }

        LazyColumn(
            modifier = Modifier.fillMaxSize(),
            state = remember(
                key1 = uiState.section,
                key2 = track?.id.takeIf { uiState.section == DiscoverySection.Lyrics }
            ) { LazyListState() },
            verticalArrangement = Arrangement.spacedBy(space = 12.dp)
        ) {
            if (uiState.section == DiscoverySection.Recommendations
                && recommendationBannerUiState != null
            ) {
                item {
                    RecommendationBanner(
                        recommendationBannerUiState = recommendationBannerUiState,
                        isLoading = uiState.isLoading,
                        modifier = Modifier.fillMaxWidth()
                            .padding(horizontal = 16.dp, vertical = 4.dp)
                    )
                }
            }

            item {
                DiscoverySectionHeader(
                    title = stringResource(
                        resource = when (uiState.section) {
                            DiscoverySection.Recommendations -> Res.string.discovery_for_you
                            DiscoverySection.Favorites -> Res.string.discovery_collection
                            DiscoverySection.Lyrics -> Res.string.discovery_lyrics
                        }
                    ),
                    isLoading = uiState.isLoading,
                    onRefresh = { onEvent(DiscoveryEvent.Refresh) },
                    modifier = Modifier.fillMaxWidth()
                        .padding(horizontal = 16.dp),
                    trackCount = uiState.content.tracks.takeIf { uiState.section == DiscoverySection.Recommendations && !uiState.isLoading }
                        ?.size
                )
            }

            itemsIndexed(items = uiState.content.tracks, key = { _, track -> track.id }) { index, track ->
                MTrackRow(
                    trackNumber = index + 1,
                    title = track.title,
                    artist = track.artist,
                    durationSeconds = track.durationSeconds,
                    thumbnailUrl = track.thumbnailUrl,
                    modifier = Modifier.fillMaxWidth()
                        .padding(horizontal = 16.dp),
                    trailingContent = {
                        Row(
                            horizontalArrangement = Arrangement.spacedBy(space = 6.dp),
                            verticalAlignment = Alignment.CenterVertically
                        ) {
                            IconButton(
                                onClick = { onEvent(DiscoveryEvent.AddToQueue(track = track)) },
                                enabled = !uiState.isCommandPending && track.uri.isNotBlank()
                            ) {
                                Icon(
                                    painter = painterResource(resource = Res.drawable.ic_discovery_plus),
                                    contentDescription = stringResource(
                                        resource = Res.string.discovery_add_track,
                                        formatArgs = arrayOf(track.title)
                                    ),
                                    tint = MaterialTheme.colorScheme.secondary
                                )
                            }

                            if (uiState.section == DiscoverySection.Favorites) {
                                MQueueRemoveButton(
                                    contentDescription = stringResource(
                                        resource = Res.string.discovery_remove_track,
                                        formatArgs = arrayOf(track.title)
                                    ),
                                    onClick = { onEvent(DiscoveryEvent.RemoveFavorite(favoriteId = track.id)) },
                                    enabled = !uiState.isCommandPending
                                )
                            }
                        }
                    }
                )
            }

            if (uiState.section == DiscoverySection.Lyrics && !uiState.content.text.isNullOrBlank()) {
                item {
                    Column(modifier = Modifier.padding(all = 16.dp)) {
                        MText(
                            textAlign = TextAlign.Start,
                            color = MaterialTheme.colorScheme.onSurface,
                            text = "${uiState.content.title} \u00b7 ${uiState.content.artist}"
                        )
                        MText(
                            textAlign = TextAlign.Start,
                            color = MaterialTheme.colorScheme.onSurface,
                            text = uiState.content.text.orEmpty(),
                            style = MaterialTheme.typography.bodyLarge,
                            modifier = Modifier.padding(top = 16.dp)
                        )
                    }
                }
            }

            when {
                uiState.isLoading -> {
                    item {
                        MLoadingScreen(
                            modifier = Modifier.fillMaxWidth()
                                .height(height = 100.dp)
                        )
                    }
                }

                uiState.hasError -> {
                    item {
                        MErrorScreen(
                            errorMessage = stringResource(resource = Res.string.discovery_error),
                            onClick = { onEvent(DiscoveryEvent.Refresh) },
                            modifier = Modifier.fillMaxWidth()
                                .heightIn(min = 160.dp)
                        )
                    }
                }

                uiState.content.tracks.isEmpty()
                    && uiState.content.text.isNullOrBlank() -> {
                    item {
                        MText(
                            textAlign = TextAlign.Start,
                            color = MaterialTheme.colorScheme.onSurface,
                            text = stringResource(
                                resource = when (uiState.section) {
                                    DiscoverySection.Favorites -> Res.string.discovery_empty_favorites
                                    DiscoverySection.Lyrics -> Res.string.discovery_empty_lyrics
                                    DiscoverySection.Recommendations -> Res.string.discovery_empty_recommendations
                                }
                            ),
                            modifier = Modifier.padding(all = 24.dp)
                        )
                    }
                }
            }

            if (uiState.content.hasMore && !uiState.isLoading) {
                item {
                    OutlinedButton(
                        onClick = { onEvent(DiscoveryEvent.NextPage) },
                        modifier = Modifier.padding(horizontal = 16.dp)
                    ) {
                        MText(
                            textAlign = TextAlign.Start,
                            color = LocalContentColor.current,
                            text = stringResource(resource = Res.string.discovery_more)
                        )
                    }
                }
            }

            if (uiState.section == DiscoverySection.Recommendations || uiState.section == DiscoverySection.Favorites) {
                item(key = "autoplay-footer") {
                    AutoplayNavigationRow(
                        onClick = { onEvent(DiscoveryEvent.ServerSettingsClicked) },
                        modifier = Modifier.fillMaxWidth()
                            .padding(start = 16.dp, end = 16.dp, top = 8.dp, bottom = 20.dp)
                    )
                }
            }

        }
    }

    if (uiState.showMusicStatus) {
        MMusicStatusSheet(
            state = musicStatusSheetState(
                currentTrack = currentTrack,
                isConnected = uiState.isConnected,
                isRefreshing = uiState.isLoading || uiState.isMusicStatusLoading,
                musicStatus = uiState.musicStatus,
                isLoading = uiState.isMusicStatusLoading
            ),
            onRefresh = { onEvent(DiscoveryEvent.Refresh) },
            onDismiss = { onEvent(DiscoveryEvent.MusicStatusDismissed) }
        )
    }
}

@Preview(showBackground = true)
@Composable
private fun DiscoveryFavoritesPreview() {
    MelodiasMarioTheme(themeMode = MelodiasMarioThemeMode.Dark) {
        DiscoveryScreen(
            uiState = DiscoveryUiState(
                section = DiscoverySection.Favorites,
                isLoading = false,
                content = DiscoveryPage(
                    tracks = listOf(
                        DiscoveryTrack(
                            id = "1",
                            title = "Resonance",
                            artist = "HOME",
                            uri = "https://example.com/track",
                            thumbnailUrl = null,
                            durationSeconds = 213
                        )
                    )
                )
            ),
            onEvent = {}
        )
    }
}

@Preview(showBackground = true)
@Composable
private fun DiscoveryEmptyPreview() {
    MelodiasMarioTheme(themeMode = MelodiasMarioThemeMode.Dark) {
        DiscoveryScreen(
            uiState = DiscoveryUiState(section = DiscoverySection.Favorites, isLoading = false),
            onEvent = {}
        )
    }
}

@Preview(showBackground = true)
@Composable
private fun DiscoveryErrorPreview() {
    MelodiasMarioTheme(themeMode = MelodiasMarioThemeMode.Light) {
        DiscoveryScreen(
            uiState = DiscoveryUiState(isLoading = false, hasError = true),
            onEvent = {}
        )
    }
}

@Preview(showBackground = true)
@Composable
private fun DiscoveryRecommendationsLongTitlePreview() {
    MelodiasMarioTheme(themeMode = MelodiasMarioThemeMode.Dark) {
        DiscoveryScreen(
            uiState = DiscoveryUiState(
                section = DiscoverySection.Recommendations,
                isLoading = false,
                recommendationBanner = RecommendationBannerUiState(
                    sourceTrackUri = "preview:nightcall",
                    sourceTrackTitle = "Nightcall",
                    sourceArtworkUrl = null
                ),
                content = DiscoveryPage(
                    tracks = listOf(
                        DiscoveryTrack(
                            id = "1",
                            title = "Resonance with an extended live arrangement and remastered edition",
                            artist = "HOME",
                            uri = "https://example.com/track",
                            thumbnailUrl = null,
                            durationSeconds = 213
                        )
                    )
                )
            ),
            onEvent = {}
        )
    }
}
