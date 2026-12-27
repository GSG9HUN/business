package com.dc.melodiasmario.feature.currenttrack.ui.components

import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.Image
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.Button
import androidx.compose.material3.CircularProgressIndicator
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Surface
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.tooling.preview.Preview
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MText
import com.dc.melodiasmario.feature.currenttrack.generated.resources.Res
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_idle_action
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_idle_description
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_idle_title
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_join_action
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_join_description
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_join_loading
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_join_title
import org.jetbrains.compose.resources.painterResource
import org.jetbrains.compose.resources.stringResource
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.heightIn
import androidx.compose.material3.Icon
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.Res as CommonUiRes
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.ic_add
import com.dc.melodiasmario.feature.currenttrack.generated.resources.ic_player_headphones
import com.dc.melodiasmario.feature.currenttrack.generated.resources.now_playing_idle
import com.dc.melodiasmario.feature.currenttrack.generated.resources.now_playing_join

/**
 * Displays the disconnected or connected idle player.
 */
@Composable
internal fun CurrentTrackPlaceholder(
    isConnectedToVoice: Boolean,
    isJoining: Boolean,
    enabled: Boolean,
    onJoinClick: () -> Unit,
    onAddMusicClick: () -> Unit,
    modifier: Modifier = Modifier
) {
    val title = stringResource(
        resource = if (isConnectedToVoice) {
            Res.string.currenttrack_idle_title
        } else {
            Res.string.currenttrack_join_title
        }
    )

    val description = stringResource(
        resource = if (isConnectedToVoice) {
            Res.string.currenttrack_idle_description
        } else {
            Res.string.currenttrack_join_description
        }
    )

    val actionText = stringResource(
        resource = when {
            isConnectedToVoice -> Res.string.currenttrack_idle_action
            isJoining -> Res.string.currenttrack_join_loading
            else -> Res.string.currenttrack_join_action
        }
    )

    Surface(
        modifier = modifier.fillMaxWidth(),
        shape = RoundedCornerShape(size = 18.dp),
        color = MaterialTheme.colorScheme.surfaceContainer,
        border = BorderStroke(
            width = 1.dp,
            color = MaterialTheme.colorScheme.outlineVariant
        )
    ) {
        Column(
            modifier = Modifier.padding(start = 12.dp, top = 12.dp, end = 12.dp, bottom = 16.dp),
            horizontalAlignment = Alignment.CenterHorizontally
        ) {
            EmptyPlayerArtwork(isConnectedToVoice = isConnectedToVoice)

            Spacer(modifier = Modifier.height(height = 17.dp))

            MText(
                text = title,
                color = MaterialTheme.colorScheme.onSurface,
                fontSize = 22.sp,
                lineHeight = 28.sp,
                fontWeight = FontWeight.Bold,
                letterSpacing = (-0.52).sp,
                textAlign = TextAlign.Center
            )

            Spacer(modifier = Modifier.height(height = 6.dp))

            MText(
                modifier = Modifier
                    .padding(horizontal = 12.dp)
                    .heightIn(min = 40.dp),
                text = description,
                color = MaterialTheme.colorScheme.onSurfaceVariant,
                fontSize = 14.sp,
                lineHeight = 20.sp,
                textAlign = TextAlign.Center
            )

            Spacer(modifier = Modifier.height(height = 17.dp))

            Button(
                modifier = Modifier
                    .fillMaxWidth()
                    .padding(horizontal = 4.dp)
                    .height(height = 48.dp),
                enabled = enabled && !isJoining,
                shape = RoundedCornerShape(size = 14.dp),
                onClick = if (isConnectedToVoice) {
                    onAddMusicClick
                } else {
                    onJoinClick
                }
            ) {
                Row(
                    horizontalArrangement = Arrangement.spacedBy(
                        space = 10.dp
                    ),
                    verticalAlignment = Alignment.CenterVertically
                ) {
                    if (isJoining && !isConnectedToVoice) {
                        CircularProgressIndicator(
                            modifier = Modifier.size(size = 18.dp),
                            strokeWidth = 2.dp
                        )
                    } else {
                        Icon(
                            modifier = Modifier.size(size = 21.dp),
                            painter = painterResource(
                                resource = if (isConnectedToVoice) {
                                    CommonUiRes.drawable.ic_add
                                } else {
                                    Res.drawable.ic_player_headphones
                                }
                            ),
                            contentDescription = null
                        )
                    }

                    MText(
                        text = actionText,
                        fontSize = 15.sp,
                        fontWeight = FontWeight.Bold
                    )
                }
            }
        }
    }
}

/**
 * Displays the artwork associated with the current voice state.
 */
@Composable
private fun EmptyPlayerArtwork(isConnectedToVoice: Boolean) {
    val artwork = if (isConnectedToVoice) {
        Res.drawable.now_playing_idle
    } else {
        Res.drawable.now_playing_join
    }

    Image(
        modifier = Modifier
            .fillMaxWidth()
            .height(height = 238.dp)
            .clip(shape = RoundedCornerShape(size = 12.dp)),
        painter = painterResource(resource = artwork),
        contentDescription = null,
        contentScale = ContentScale.Crop
    )
}

@Preview(name = "Disconnected", group = "CurrentTrackPlaceholder")
@Composable
private fun CurrentTrackPlaceholderDisconnectedPreview() {
    CurrentTrackPlaceholder(
        isConnectedToVoice = false,
        isJoining = false,
        enabled = true,
        onJoinClick = {},
        onAddMusicClick = {}
    )
}

@Preview(name = "Joining", group = "CurrentTrackPlaceholder")
@Composable
private fun CurrentTrackPlaceholderJoiningPreview() {
    CurrentTrackPlaceholder(
        isConnectedToVoice = false,
        isJoining = true,
        enabled = true,
        onJoinClick = {},
        onAddMusicClick = {}
    )
}

@Preview(name = "Connected idle", group = "CurrentTrackPlaceholder")
@Composable
private fun CurrentTrackPlaceholderConnectedPreview() {
    CurrentTrackPlaceholder(
        isConnectedToVoice = true,
        isJoining = false,
        enabled = true,
        onJoinClick = {},
        onAddMusicClick = {}
    )
}

@Preview(name = "Disabled", group = "CurrentTrackPlaceholder")
@Composable
private fun CurrentTrackPlaceholderDisabledPreview() {
    CurrentTrackPlaceholder(
        isConnectedToVoice = false,
        isJoining = false,
        enabled = false,
        onJoinClick = {},
        onAddMusicClick = {}
    )
}
