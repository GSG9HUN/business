package com.dc.melodiasmario.feature.currenttrack.ui

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.rememberLazyListState
import androidx.compose.material3.Button
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.alpha
import androidx.compose.ui.graphics.graphicsLayer
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.tooling.preview.Preview
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.dc.melodiasmario.core.commonui.components.MErrorScreen
import com.dc.melodiasmario.core.commonui.components.MLoadingScreen
import com.dc.melodiasmario.core.commonui.components.MTrackItemRow
import com.dc.melodiasmario.core.commonui.components.queueBatchItems
import com.dc.melodiasmario.core.commonui.designsystem.components.dialog.MMoreAction
import com.dc.melodiasmario.core.commonui.designsystem.components.dialog.MMoreActionsDialog
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MText
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.guild_status_connected
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.guild_status_disconnected
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.Res as CommonUiRes
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.guild_status_in_voice_channel
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.guild_status_unknown
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_title
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.queue_action_remove_content_description
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.server_settings_content_description
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioTheme
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioThemeMode
import com.dc.melodiasmario.core.commonui.floatingactionbutton.FloatingActionButtonConfig
import com.dc.melodiasmario.core.commonui.floatingactionbutton.FloatingActionButtonIcon
import com.dc.melodiasmario.core.commonui.floatingactionbutton.SetFloatingActionButtonConfig
import com.dc.melodiasmario.core.commonui.guild.botStatusText
import com.dc.melodiasmario.core.commonui.music.components.MAddMusicSheet
import com.dc.melodiasmario.core.commonui.music.components.MMusicStatusSheet
import com.dc.melodiasmario.core.commonui.music.components.rememberMAddMusicLabels
import com.dc.melodiasmario.core.commonui.music.mapper.musicStatusSheetState
import com.dc.melodiasmario.core.commonui.reorder.ReorderDragContainer
import com.dc.melodiasmario.core.commonui.reorder.ReorderableListDefaults
import com.dc.melodiasmario.core.commonui.topbar.SetTopBarConfig
import com.dc.melodiasmario.core.commonui.topbar.TopBarAction
import com.dc.melodiasmario.core.commonui.topbar.TopBarConfig
import com.dc.melodiasmario.core.commonui.topbar.TopBarNavigationIcon
import com.dc.melodiasmario.core.model.currenttrack.CurrentTrack
import com.dc.melodiasmario.core.model.currenttrack.RepeatMode
import com.dc.melodiasmario.core.model.currenttrack.Track
import com.dc.melodiasmario.core.model.guild.BotStatus
import com.dc.melodiasmario.core.presentation.music.state.MAddMusicSheetState
import com.dc.melodiasmario.feature.currenttrack.generated.resources.Res
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_add_content_description
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_clear_queue_action
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_empty_message
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_empty_title
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_more_content_description
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_more_message
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_more_title
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_next_content_description
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_next_section_title
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_pause_content_description
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_play_content_description
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_preview_error
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_previous_content_description
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_profile_content_description
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_queue_drag_handle_content_description
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_queue_move_down_action
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_queue_move_up_action
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_repeat_content_description
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_retry
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_shuffle_action
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_status_unknown
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_topbar_title
import com.dc.melodiasmario.feature.currenttrack.presentation.CurrentTrackEvent
import com.dc.melodiasmario.feature.currenttrack.presentation.dialog.CurrentTrackDialog
import com.dc.melodiasmario.feature.currenttrack.presentation.state.CurrentTrackHeaderUiState
import com.dc.melodiasmario.feature.currenttrack.presentation.state.CurrentTrackPlaybackUiState
import com.dc.melodiasmario.feature.currenttrack.presentation.state.CurrentTrackQueueUiState
import com.dc.melodiasmario.feature.currenttrack.presentation.state.CurrentTrackUiState
import com.dc.melodiasmario.feature.currenttrack.presentation.state.NowPlayingState
import com.dc.melodiasmario.feature.currenttrack.ui.components.AudioEffectsNavigationButton
import com.dc.melodiasmario.feature.currenttrack.ui.components.CurrentTrackPlaceholder
import com.dc.melodiasmario.feature.currenttrack.ui.components.CurrentTrackSettingsSummary
import com.dc.melodiasmario.feature.currenttrack.ui.components.CurrentTrackSkeleton
import com.dc.melodiasmario.feature.currenttrack.ui.components.DiscoveryNavigationButton
import com.dc.melodiasmario.feature.currenttrack.ui.components.NowPlayingCard
import com.dc.melodiasmario.feature.currenttrack.ui.components.QueueEmptyCard
import org.jetbrains.compose.resources.stringResource

/**
 * Renders current track screen from the supplied parameters and forwards interaction callbacks.
 */
@Composable
fun CurrentTrackScreen(
    modifier: Modifier,
    uiState: CurrentTrackUiState,
    onEvent: (currentTrackEvent: CurrentTrackEvent) -> Unit
) {
    val topBarTitleFallback = stringResource(resource = Res.string.currenttrack_topbar_title)
    val topBarTitle = uiState.header.guildName.ifBlank { topBarTitleFallback }
    val topBarSubtitle = botStatusText(
        isConnectedToVoice = uiState.header.guildBotStatus?.isConnectedToVoice,
        connectedVoiceChannelName = uiState.header.guildBotStatus?.connectedVoiceChannelName,
        connectedVoiceUserCount = uiState.header.guildBotStatus?.connectedVoiceUserCount ?: 0,
        connectedText = stringResource(resource = CommonUiRes.string.guild_status_connected),
        disconnectedText = stringResource(resource = CommonUiRes.string.guild_status_disconnected),
        unknownText = stringResource(resource = CommonUiRes.string.guild_status_unknown),
        connectedInVoiceSuffix = stringResource(resource = CommonUiRes.string.guild_status_in_voice_channel)
    )

    val nowPlayingState = uiState.nowPlayingState
    val hasActiveTrack = nowPlayingState == NowPlayingState.Active
    val isConnectedToVoice = uiState.header.guildBotStatus?.isConnectedToVoice == true
    val showFavoritesShortcut = !hasActiveTrack

    val addContentDescription = stringResource(resource = Res.string.currenttrack_add_content_description)
    val emptyTitle = stringResource(resource = Res.string.currenttrack_empty_title)
    val emptyMessage = stringResource(resource = Res.string.currenttrack_empty_message)
    val nextSectionTitle = stringResource(resource = Res.string.currenttrack_next_section_title)
    val profileContentDescription =
        stringResource(resource = Res.string.currenttrack_profile_content_description)
    val playPauseContentDescription = stringResource(
        resource = if (uiState.playback.isPlaying) {
            Res.string.currenttrack_pause_content_description
        } else {
            Res.string.currenttrack_play_content_description
        }
    )
    val removeContentDescription =
        stringResource(resource = CommonUiRes.string.queue_action_remove_content_description)
    val dragHandleContentDescription =
        stringResource(resource = Res.string.currenttrack_queue_drag_handle_content_description)
    val moveUpContentDescription = stringResource(resource = Res.string.currenttrack_queue_move_up_action)
    val moveDownContentDescription = stringResource(resource = Res.string.currenttrack_queue_move_down_action)
    val queueItemSpacing = ReorderableListDefaults.ItemSpacing
    val listState = rememberLazyListState()

    SetTopBarConfig(
        config = TopBarConfig(
            title = topBarTitle,
            subTitle = topBarSubtitle,
            isSubtitleLoading = nowPlayingState == NowPlayingState.Loading,
            navigationIcon = TopBarNavigationIcon.Avatar(
                name = uiState.header.guildName,
                imageUrl = uiState.header.guildIconUrl,
                onClick = { onEvent(CurrentTrackEvent.GuildClicked) }
            ),
            actions = listOf(
                TopBarAction.Info(
                    onClick = { onEvent(CurrentTrackEvent.MusicStatusClicked) },
                    contentDescription = stringResource(resource = CommonUiRes.string.music_status_title)
                ),
                TopBarAction.Settings(
                    onClick = { onEvent(CurrentTrackEvent.ServerSettingsClicked) },
                    contentDescription = stringResource(resource = CommonUiRes.string.server_settings_content_description)
                ),
                TopBarAction.Profile(
                    name = uiState.header.profileName.ifBlank { topBarTitleFallback },
                    imageUrl = uiState.header.profileAvatarUrl,
                    onClick = { onEvent(CurrentTrackEvent.ProfileClicked) },
                    contentDescription = profileContentDescription
                )
            )
        )
    )

    SetFloatingActionButtonConfig(
        config = uiState
            .takeIf { screenState -> hasActiveTrack && screenState.errorMessage == null }
            ?.let {
                FloatingActionButtonConfig(
                    icon = FloatingActionButtonIcon.Add,
                    contentDescription = addContentDescription,
                    onClick = { onEvent(CurrentTrackEvent.AddToQueueClicked) }
                )
            }
    )

    Column(
        modifier = modifier.fillMaxSize()
    ) {
        HorizontalDivider()

        when {
            //nowPlayingState == NowPlayingState.Loading ->
            NowPlayingState.Loading == NowPlayingState.Loading -> {
                CurrentTrackSkeleton(
                    modifier = Modifier
                        .fillMaxWidth()
                        .weight(weight = 1f)
                        .padding(all = 12.dp)
                )
            }

            uiState.errorMessage != null -> MErrorScreen(
                modifier = Modifier.fillMaxWidth()
                    .weight(weight = 1f),
                errorMessage = requireNotNull(value = uiState.errorMessage),
                onClick = { onEvent(CurrentTrackEvent.RefreshClicked) }
            )

            uiState.playback.currentTrack?.currentTrack == null && uiState.queue.tracks.isEmpty() -> {


            }

            else -> ReorderDragContainer(
                modifier = Modifier.fillMaxWidth()
                    .weight(weight = 1f),
                listState = listState,
                itemKeys = uiState.queue.tracks.mapIndexed { index, track ->
                    track.queueItemId?.let { queueItemId -> "queued:$queueItemId" } ?: "${track.id}:$index"
                },
                enabled = uiState.queue.tracks.isNotEmpty() && !uiState.actions.isCommandInFlight,
                onMove = { fromIndex, toIndex ->
                    val track = uiState.queue.tracks[fromIndex]

                    onEvent(
                        CurrentTrackEvent.MoveToIndexClicked(
                            trackId = track.id,
                            fromIndex = fromIndex,
                            toIndex = toIndex
                        )
                    )
                },
                dragOverlay = { index ->
                    val track = uiState.queue.tracks[index]

                    MTrackItemRow(
                        modifier = Modifier.alpha(alpha = 0.85f)
                            .graphicsLayer {
                                shadowElevation = 16.dp.toPx()
                            },
                        trackNumber = index + 1,
                        title = track.title,
                        artist = track.artist,
                        durationSeconds = track.durationSeconds,
                        thumbnailUrl = track.thumbnailUrl,
                        removeContentDescription = removeContentDescription,
                        dragHandleContentDescription = dragHandleContentDescription,
                        moveUpContentDescription = moveUpContentDescription,
                        moveDownContentDescription = moveDownContentDescription,
                        isFirst = index == 0,
                        isLast = index == uiState.queue.tracks.lastIndex,
                        enabled = false,
                        dragEnabled = false
                    )
                }
            ) { draggedIndex ->
                LazyColumn(
                    state = listState,
                    modifier = Modifier.fillMaxWidth()
                        .weight(weight = 1f),
                    contentPadding = PaddingValues(
                        start = 12.dp,
                        top = 12.dp,
                        end = 12.dp,
                        bottom = 96.dp
                    ),
                    verticalArrangement = Arrangement.spacedBy(space = queueItemSpacing)
                ) {

                    if (uiState.playback.currentTrack?.currentTrack != null) {
                        item {
                            NowPlayingCard(
                                isFavorite = uiState.favorite.favoriteId != null,
                                isFavoriteLoading = uiState.favorite.isLoading,
                                hasFavoriteError = uiState.favorite.hasError,
                                onFavoriteClick = { onEvent(CurrentTrackEvent.FavoriteClicked) },
                                currentTrack = requireNotNull(value = uiState.playback.currentTrack),
                                isPlaying = uiState.playback.isPlaying,
                                repeatMode = uiState.playback.repeatMode,
                                isPlayPauseLoading = uiState.actions.isPlayPauseLoading,
                                repeatContentDescription = stringResource(resource = Res.string.currenttrack_repeat_content_description),
                                previousContentDescription = stringResource(resource = Res.string.currenttrack_previous_content_description),
                                playPauseContentDescription = playPauseContentDescription,
                                nextContentDescription = stringResource(resource = Res.string.currenttrack_next_content_description),
                                moreContentDescription = stringResource(resource = Res.string.currenttrack_more_content_description),
                                onRepeatClick = { onEvent(CurrentTrackEvent.RepeatClicked) },
                                onPreviousClick = { onEvent(CurrentTrackEvent.PreviousClicked) },
                                onPlayPauseClick = { onEvent(CurrentTrackEvent.PlayPauseClicked) },
                                onNextClick = { onEvent(CurrentTrackEvent.NextClicked) },
                                onMoreClick = { onEvent(CurrentTrackEvent.MoreClicked) },
                                isSeekEnabled = !uiState.actions.isCommandInFlight && uiState.playback.isConnected,
                                isSeekLoading = uiState.actions.isSeekLoading,
                                isVolumeEnabled = !uiState.actions.isCommandInFlight && uiState.playback.isConnected,
                                isVolumeLoading = uiState.actions.isVolumeLoading,
                                onVolumeRequested = { guildId, volumePercent ->
                                    onEvent(CurrentTrackEvent.VolumeRequested(guildId = guildId, volumePercent = volumePercent))
                                },
                                onSeekRequested = { positionSeconds, expectedPlaybackOperationId ->
                                    onEvent(
                                        CurrentTrackEvent.SeekRequested(
                                            positionSeconds = positionSeconds,
                                            expectedPlaybackOperationId = expectedPlaybackOperationId
                                        )
                                    )
                                }
                            )
                        }
                    } else {
                        item {
                            when (nowPlayingState) {
                                NowPlayingState.Disconnected,
                                NowPlayingState.Idle -> {
                                    CurrentTrackPlaceholder(
                                        isConnectedToVoice = isConnectedToVoice,
                                        isJoining = uiState.actions.isJoining,
                                        enabled = !uiState.actions.isCommandInFlight,
                                        onJoinClick = { onEvent(CurrentTrackEvent.JoinClicked) },
                                        onAddMusicClick = { onEvent(CurrentTrackEvent.AddToQueueClicked) }
                                    )
                                }

                                NowPlayingState.Unknown -> {
                                    Column(
                                        modifier = Modifier
                                            .fillMaxWidth()
                                            .padding(all = 24.dp),
                                        horizontalAlignment = Alignment.CenterHorizontally,
                                        verticalArrangement = Arrangement.spacedBy(space = 12.dp)
                                    ) {
                                        MText(
                                            text = stringResource(
                                                resource = Res.string.currenttrack_status_unknown
                                            ),
                                            color = MaterialTheme.colorScheme.onSurfaceVariant,
                                            textAlign = TextAlign.Center
                                        )

                                        Button(onClick = { onEvent(CurrentTrackEvent.RefreshClicked) }) {
                                            MText(text = stringResource(resource = Res.string.currenttrack_retry))
                                        }
                                    }
                                }

                                NowPlayingState.Active,
                                NowPlayingState.Loading -> Unit
                            }
                        }
                    }

                    if (hasActiveTrack) {
                        item {
                            CurrentTrackSettingsSummary(
                                musicStatus = uiState.musicStatus,
                                isLoading = uiState.isMusicStatusLoading,
                                currentTrack = uiState.playback.currentTrack,
                                onVotingClick = { onEvent(CurrentTrackEvent.MusicStatusClicked) }
                            )
                        }
                    }

                    item(key = "player-shortcuts") {
                        Row(
                            modifier = Modifier.fillMaxWidth(),
                            horizontalArrangement = Arrangement.spacedBy(space = 8.dp)
                        ) {
                            AudioEffectsNavigationButton(
                                modifier = Modifier.weight(weight = 1f),
                                enabled = isConnectedToVoice,
                                onClick = { onEvent(CurrentTrackEvent.AudioEffectsClicked) }
                            )

                            DiscoveryNavigationButton(
                                modifier = Modifier.weight(weight = 1f),
                                favorites = showFavoritesShortcut,
                                onClick = {
                                    onEvent(CurrentTrackEvent.DiscoveryClicked(favorites = showFavoritesShortcut))
                                }
                            )
                        }
                    }

                    item {
                        MText(
                            modifier = Modifier.padding(start = 4.dp, top = 2.dp),
                            text = nextSectionTitle,
                            color = MaterialTheme.colorScheme.onSurfaceVariant,
                            textAlign = TextAlign.Start,
                            fontSize = 12.sp,
                            fontWeight = FontWeight.Bold
                        )
                    }

                    if (uiState.queue.tracks.isEmpty()
                        && uiState.queue.displayTracks.isEmpty()) {
                        item {
                            QueueEmptyCard()
                        }
                    } else {
                        queueBatchItems(
                            items = uiState.queue.tracks,
                            displayTracks = uiState.queue.displayTracks,
                            key = { index, track -> track.queueItemId?.let { queueItemId -> "queued:$queueItemId" } ?: "${track.id}:$index" }
                        ) { index, track ->
                            MTrackItemRow(
                                modifier = Modifier.animateItem()
                                    .alpha(
                                        alpha = if (index == draggedIndex) 0f else 1f
                                    ),
                                trackNumber = index + 1,
                                title = track.title,
                                artist = track.artist,
                                durationSeconds = track.durationSeconds,
                                thumbnailUrl = track.thumbnailUrl,
                                removeContentDescription = removeContentDescription,
                                dragHandleContentDescription = dragHandleContentDescription,
                                moveUpContentDescription = moveUpContentDescription,
                                moveDownContentDescription = moveDownContentDescription,
                                isFirst = index == 0,
                                isLast = index == uiState.queue.tracks.lastIndex,
                                enabled = !uiState.actions.isCommandInFlight &&
                                        draggedIndex == null,
                                dragEnabled = false,
                                onRemove = {
                                    onEvent(
                                        CurrentTrackEvent.RemoveFromQueueClicked(
                                            trackId = track.id,
                                            index = index
                                        )
                                    )
                                },
                                onMoveUp = {
                                    onEvent(
                                        CurrentTrackEvent.MoveToIndexClicked(
                                            trackId = track.id,
                                            fromIndex = index,
                                            toIndex = index - 1
                                        )
                                    )
                                },
                                onMoveDown = {
                                    onEvent(
                                        CurrentTrackEvent.MoveToIndexClicked(
                                            trackId = track.id,
                                            fromIndex = index,
                                            toIndex = index + 1
                                        )
                                    )
                                }
                            )
                        }
                    }
                }
            }
        }
    }

    if (uiState.dialog is CurrentTrackDialog.AddToQueue) {
        MAddMusicSheet(
            mAddMusicSheetState = uiState.addMusic,
            mAddMusicLabels = rememberMAddMusicLabels(),
            onDismiss = { onEvent(CurrentTrackEvent.DialogDismissed) },
            onModeChanged = { addMusicMode -> onEvent(CurrentTrackEvent.AddMusicModeChanged(mode = addMusicMode)) },
            onManualDraftChanged = { manualDraft -> onEvent(CurrentTrackEvent.AddToQueueDraftChanged(value = manualDraft)) },
            onManualConfirm = { onEvent(CurrentTrackEvent.AddToQueueConfirmed) },
            onSearchQueryChanged = { searchQuery -> onEvent(CurrentTrackEvent.SearchQueryChanged(query = searchQuery)) },
            onSearchSubmitted = { onEvent(CurrentTrackEvent.SearchSubmitted) },
            onProviderChanged = { providerId -> onEvent(CurrentTrackEvent.SearchProviderChanged(providerId = providerId)) },
            onKindChanged = { musicSearchKind -> onEvent(CurrentTrackEvent.SearchKindChanged(kind = musicSearchKind)) },
            onResultClicked = { searchResultId -> onEvent(CurrentTrackEvent.SearchResultClicked(resultId = searchResultId)) },
            onSelectedResultAddClicked = { onEvent(CurrentTrackEvent.SelectedSearchResultAddClicked) },
            onNextPageRequested = { onEvent(CurrentTrackEvent.SearchNextPageRequested) },
            onSearchRetryClicked = { onEvent(CurrentTrackEvent.SearchRetryClicked) },
            onCapabilitiesRetryClicked = { onEvent(CurrentTrackEvent.SearchCapabilitiesRetryClicked) }
        )
    }

    if (uiState.dialog is CurrentTrackDialog.MoreActions) {
        MMoreActionsDialog(
            title = stringResource(resource = Res.string.currenttrack_more_title),
            message = stringResource(resource = Res.string.currenttrack_more_message),
            actions = listOf(
                MMoreAction(
                    text = stringResource(resource = Res.string.currenttrack_shuffle_action),
                    onClick = { onEvent(CurrentTrackEvent.ShuffleClicked) },
                    enabled = !uiState.actions.isShuffleQueueLoading
                ),
                MMoreAction(
                    text = stringResource(resource = Res.string.currenttrack_clear_queue_action),
                    onClick = { onEvent(CurrentTrackEvent.ClearQueueClicked) },
                    isDestructive = true,
                    enabled = !uiState.actions.isClearQueueLoading
                )
            ),
            onDismiss = { onEvent(CurrentTrackEvent.DialogDismissed) }
        )
    }

    if (uiState.showMusicStatus) {
        MMusicStatusSheet(
            state = musicStatusSheetState(
                currentTrack = uiState.playback.currentTrack,
                isConnected = uiState.playback.isConnected,
                isRefreshing = uiState.isLoading || uiState.isMusicStatusLoading,
                musicStatus = uiState.musicStatus,
                isLoading = uiState.isMusicStatusLoading
            ),
            onRefresh = { onEvent(CurrentTrackEvent.RefreshClicked) },
            onDismiss = { onEvent(CurrentTrackEvent.MusicStatusDismissed) }
        )
    }
}

@Composable
@Preview(showBackground = true)
private fun CurrentTrackScreenPreview() {
    MelodiasMarioTheme(
        themeMode = MelodiasMarioThemeMode.Dark
    ) {
        CurrentTrackScreen(
            modifier = Modifier,
            uiState = CurrentTrackUiState(
                playback = CurrentTrackPlaybackUiState(
                    currentTrack = previewCurrentTrack,
                    isPlaying = true,
                    repeatMode = RepeatMode.ALL
                ),
                queue = CurrentTrackQueueUiState(
                    tracks = previewNextTracks
                )
            ),
            onEvent = {}
        )
    }
}

@Composable
@Preview(showBackground = true)
private fun CurrentTrackScreenErrorPreview() {
    MelodiasMarioTheme(
        themeMode = MelodiasMarioThemeMode.Dark
    ) {
        CurrentTrackScreen(
            modifier = Modifier,
            uiState = CurrentTrackUiState(
                isLoading = false,
                errorMessage = stringResource(resource = Res.string.currenttrack_preview_error)
            ),
            onEvent = {}
        )
    }
}

@Composable
@Preview(showBackground = true)
private fun CurrentTrackScreenEmptyPreview() {
    MelodiasMarioTheme(
        themeMode = MelodiasMarioThemeMode.Dark
    ) {
        CurrentTrackScreen(
            modifier = Modifier,
            uiState = CurrentTrackUiState(
                header = CurrentTrackHeaderUiState(
                    guildName = "Business business"
                )
            ),
            onEvent = {}
        )
    }
}

@Composable
@Preview(showBackground = true)
private fun CurrentTrackScreenAddToQueueDialogPreview() {
    MelodiasMarioTheme(
        themeMode = MelodiasMarioThemeMode.Dark
    ) {
        CurrentTrackScreen(
            modifier = Modifier,
            uiState = CurrentTrackUiState(
                playback = CurrentTrackPlaybackUiState(
                    currentTrack = previewCurrentTrack,
                    isPlaying = true
                ),
                queue = CurrentTrackQueueUiState(
                    tracks = previewNextTracks
                ),
                addMusic = MAddMusicSheetState(
                    manualDraft = "https://open.spotify.com/track/sample",
                    canSubmitManual = true
                ),
                dialog = CurrentTrackDialog.AddToQueue
            ),
            onEvent = {}
        )
    }
}

@Composable
@Preview(showBackground = true)
private fun CurrentTrackScreenMoreActionsDialogPreview() {
    MelodiasMarioTheme(
        themeMode = MelodiasMarioThemeMode.Dark
    ) {
        CurrentTrackScreen(
            modifier = Modifier,
            uiState = CurrentTrackUiState(
                playback = CurrentTrackPlaybackUiState(
                    currentTrack = previewCurrentTrack,
                    isPlaying = true
                ),
                queue = CurrentTrackQueueUiState(
                    tracks = previewNextTracks
                ),
                dialog = CurrentTrackDialog.MoreActions
            ),
            onEvent = {}
        )
    }
}

@Composable
@Preview(showBackground = true)
private fun CurrentTrackScreenLoadingPreview() {
    MelodiasMarioTheme(
        themeMode = MelodiasMarioThemeMode.Dark
    ) {
        CurrentTrackScreen(
            modifier = Modifier,
            uiState = CurrentTrackUiState(
                isLoading = true
            ),
            onEvent = {}
        )
    }
}

@Composable
@Preview(showBackground = true)
private fun CurrentTrackDisconnectedPreview() {
    MelodiasMarioTheme(
        themeMode = MelodiasMarioThemeMode.Dark
    ) {
        CurrentTrackScreen(
            modifier = Modifier,
            uiState = CurrentTrackUiState(
                header = CurrentTrackHeaderUiState(
                    guildName = "Business business",
                    guildBotStatus = BotStatus(
                        isConnectedToVoice = false
                    )
                )
            ),
            onEvent = {}
        )
    }
}

@Composable
@Preview(showBackground = true)
private fun CurrentTrackIdlePreview() {
    MelodiasMarioTheme(
        themeMode = MelodiasMarioThemeMode.Dark
    ) {
        CurrentTrackScreen(
            modifier = Modifier,
            uiState = CurrentTrackUiState(
                header = CurrentTrackHeaderUiState(
                    guildName = "Business business",
                    guildBotStatus = BotStatus(
                        isConnectedToVoice = true,
                        connectedVoiceChannelName = "Zene",
                        connectedVoiceUserCount = 4
                    )
                )
            ),
            onEvent = {}
        )
    }
}

private val previewNextTracks = listOf(
    Track(
        id = "2",
        title = "Blinding Lights",
        artist = "The Weeknd",
        durationSeconds = 200
    ),
    Track(
        id = "3",
        title = "Sweet Disposition",
        artist = "The Temper Trap",
        durationSeconds = 232
    ),
    Track(
        id = "4",
        title = "Instant Crush",
        artist = "Daft Punk",
        durationSeconds = 337
    )
)

private val previewCurrentTrack = CurrentTrack(
    currentTrack = Track(
        id = "1",
        title = "Midnight City",
        artist = "M83",
        durationSeconds = 243,
        requestedBy = "GSG9HUN"
    ),
    queuedTracks = previewNextTracks,
    isPlaying = true,
    positionSeconds = 103,
    repeatMode = RepeatMode.ALL
)
