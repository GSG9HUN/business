package com.dc.melodiasmario.core.commonui.music.components

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.HorizontalDivider
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.ModalBottomSheet
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.Surface
import androidx.compose.material3.rememberModalBottomSheetState
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalDensity
import androidx.compose.ui.platform.LocalWindowInfo
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.tooling.preview.Preview
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.dc.melodiasmario.core.commonui.components.MLoadingScreen
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MText
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.Res
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.ic_music_close
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_close
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_live
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_previous
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_refresh
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_title
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.refresh_button
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioTheme
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioThemeMode
import com.dc.melodiasmario.core.commonui.music.mapper.musicStatusSheetState
import com.dc.melodiasmario.core.commonui.music.state.MMusicStatusSheetState
import com.dc.melodiasmario.core.model.audioeffect.MusicSoundProfile
import com.dc.melodiasmario.core.model.currenttrack.CurrentTrack
import com.dc.melodiasmario.core.presentation.music.state.MusicStatusUiState
import org.jetbrains.compose.resources.painterResource
import org.jetbrains.compose.resources.stringResource

/**
 * Renders prepared music facts in a fully expanded, bounded sheet with aligned labels and values.
 * @param state Localized display data prepared by the owner's UI adapter.
 * @param onRefresh Requests a fresh snapshot without replaying a mutation.
 * @param onDismiss Closes the panel.
 */
@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun MMusicStatusSheet(
    state: MMusicStatusSheetState,
    onRefresh: () -> Unit,
    onDismiss: () -> Unit,
    modifier: Modifier = Modifier
) {
    val windowHeight = LocalWindowInfo.current.containerSize.height
    val maxHeight = with(receiver = LocalDensity.current) { windowHeight.toDp() * .84f }
    val shape = RoundedCornerShape(topStart = 24.dp, topEnd = 24.dp, bottomStart = 12.dp, bottomEnd = 12.dp)

    ModalBottomSheet(
        onDismissRequest = onDismiss,
        modifier = modifier.padding(horizontal = 12.dp, vertical = 10.dp),
        sheetState = rememberModalBottomSheetState(skipPartiallyExpanded = true),
        sheetMaxWidth = 390.dp,
        shape = shape,
        containerColor = MaterialTheme.colorScheme.surface,
        dragHandle = null
    ) {
        Column(
            modifier = Modifier.fillMaxWidth()
                .heightIn(max = maxHeight)
                .padding(all = 22.dp),
            verticalArrangement = Arrangement.spacedBy(space = 12.dp)
        ) {
            Row(
                modifier = Modifier.fillMaxWidth(),
                verticalAlignment = Alignment.CenterVertically
            ) {
                MText(
                    text = stringResource(resource = Res.string.music_status_title),
                    color = MaterialTheme.colorScheme.onSurface,
                    fontSize = 20.sp,
                    textAlign = TextAlign.Start,
                    fontWeight = FontWeight.Bold,
                    modifier = Modifier.weight(weight = 1f)
                )
                IconButton(onClick = onDismiss) {
                    Icon(
                        painter = painterResource(resource = Res.drawable.ic_music_close),
                        contentDescription = stringResource(resource = Res.string.music_status_close),
                        tint = MaterialTheme.colorScheme.onSurface
                    )
                }
            }
            MText(
                text = state.guildName,
                color = MaterialTheme.colorScheme.onSurfaceVariant,
                fontSize = 11.sp
            )

            if (!state.isLoading && state.errorMessage == null) {
                Surface(
                    color = if (state.isConnected) {
                        MaterialTheme.colorScheme.tertiaryContainer
                    } else {
                        MaterialTheme.colorScheme.surfaceContainerHigh
                    },
                    shape = RoundedCornerShape(size = 20.dp)
                ) {
                    MText(
                        text = stringResource(
                            resource = if (state.isConnected) Res.string.music_status_live else Res.string.music_status_previous
                        ),
                        color = if (state.isConnected) {
                            MaterialTheme.colorScheme.onTertiaryContainer
                        } else {
                            MaterialTheme.colorScheme.onSurfaceVariant
                        },
                        fontSize = 11.sp,
                        modifier = Modifier.padding(horizontal = 10.dp, vertical = 6.dp)
                    )
                }
            }

            Column(
                modifier = Modifier.weight(weight = 1f, fill = false)
                    .verticalScroll(state = rememberScrollState())
            ) {
                when {
                    state.isLoading -> MLoadingScreen(
                        modifier = Modifier.fillMaxWidth()
                            .height(height = 80.dp)
                    )
                    state.errorMessage != null -> MText(
                        text = state.errorMessage,
                        color = MaterialTheme.colorScheme.error,
                        fontSize = 12.sp,
                        textAlign = TextAlign.Start,
                        modifier = Modifier.fillMaxWidth()
                            .padding(vertical = 24.dp)
                    )
                    else -> {
                        state.details.forEach { detail ->
                            Row(
                                modifier = Modifier.fillMaxWidth()
                                    .padding(vertical = 11.dp),
                                horizontalArrangement = Arrangement.spacedBy(space = 18.dp),
                                verticalAlignment = Alignment.Top
                            ) {
                                MText(
                                    text = detail.label,
                                    textAlign = TextAlign.Start,
                                    color = MaterialTheme.colorScheme.onSurfaceVariant,
                                    fontSize = 11.sp,
                                    modifier = Modifier.weight(weight = .38f)
                                )
                                MText(
                                    text = detail.value,
                                    color = MaterialTheme.colorScheme.onSurface,
                                    fontSize = 11.sp,
                                    fontWeight = FontWeight.SemiBold,
                                    textAlign = TextAlign.End,
                                    modifier = Modifier.weight(weight = .62f)
                                )
                            }
                            HorizontalDivider(color = MaterialTheme.colorScheme.outlineVariant)
                        }
                    }
                }
            }
            OutlinedButton(
                onClick = onRefresh,
                enabled = !state.isRefreshing,
                modifier = Modifier.fillMaxWidth(),
                shape = RoundedCornerShape(size = 12.dp),
                border = BorderStroke(width = 1.dp, color = MaterialTheme.colorScheme.outlineVariant)
            ) {
                Icon(
                    painter = painterResource(resource = Res.drawable.refresh_button),
                    contentDescription = null,
                    tint = MaterialTheme.colorScheme.secondary,
                    modifier = Modifier.size(size = 18.dp)
                )
                MText(
                    text = stringResource(resource = Res.string.music_status_refresh),
                    color = MaterialTheme.colorScheme.onSurface,
                    modifier = Modifier.padding(start = 8.dp)
                )
            }
        }
    }
}

@Preview(showBackground = true)
@Composable
private fun MusicStatusSheetPreview() {
    MelodiasMarioTheme(themeMode = MelodiasMarioThemeMode.Dark) {
        MMusicStatusSheet(
            state = musicStatusSheetState(
                currentTrack = CurrentTrack(guildName = "Melodias Lounge"),
                isConnected = true,
                musicStatus = MusicStatusUiState(
                    soundProfile = MusicSoundProfile.Flat,
                    voteSkip = true,
                    persistent = false,
                    isDjRoleConfigured = false
                )
            ),
            onRefresh = {},
            onDismiss = {}
        )
    }
}
