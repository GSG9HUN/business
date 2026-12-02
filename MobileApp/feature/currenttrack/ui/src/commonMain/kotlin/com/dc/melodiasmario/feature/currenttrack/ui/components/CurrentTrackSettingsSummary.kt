package com.dc.melodiasmario.feature.currenttrack.ui.components

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Surface
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.tooling.preview.Preview
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.dc.melodiasmario.core.commonui.components.MLoadingScreen
import com.dc.melodiasmario.core.commonui.designsystem.components.display.MText
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.Res as CommonRes
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_load_failed
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_unknown
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_votes
import com.dc.melodiasmario.core.commonui.designsystem.theme.MelodiasMarioTheme
import com.dc.melodiasmario.core.commonui.music.mapper.musicSoundProfileLabel
import com.dc.melodiasmario.core.model.audioeffect.MusicSoundProfile
import com.dc.melodiasmario.core.model.currenttrack.CurrentTrack
import com.dc.melodiasmario.core.presentation.music.state.MusicStatusUiState
import com.dc.melodiasmario.feature.currenttrack.generated.resources.Res
import com.dc.melodiasmario.feature.currenttrack.generated.resources.currenttrack_skip_votes_progress
import com.dc.melodiasmario.feature.currenttrack.generated.resources.ic_player_headphones
import org.jetbrains.compose.resources.painterResource
import org.jetbrains.compose.resources.stringResource

/** Shows confirmed server sound and voting status above the playback shortcuts. */
@Composable
internal fun CurrentTrackSettingsSummary(
    musicStatus: MusicStatusUiState?,
    currentTrack: CurrentTrack?,
    onVotingClick: () -> Unit,
    modifier: Modifier = Modifier,
    isLoading: Boolean = false
) {
    when {
        isLoading -> {
            MLoadingScreen(
                modifier = modifier.fillMaxWidth()
                    .height(height = 40.dp)
            )
            return
        }
        musicStatus == null -> {
            TextButton(onClick = onVotingClick, modifier = modifier) {
                MText(
                    text = stringResource(resource = CommonRes.string.music_status_load_failed),
                    color = MaterialTheme.colorScheme.error,
                    fontSize = 11.sp,
                    textAlign = TextAlign.Start
                )
            }
            return
        }
        else -> Unit
    }

    val soundName = musicSoundProfileLabel(profile = musicStatus.soundProfile)
    val count = currentTrack?.skipVoteCount
    val required = currentTrack?.skipVotesRequired
    val votingStatus = if (count != null && required != null && required > 0) {
        stringResource(
            resource = Res.string.currenttrack_skip_votes_progress,
            formatArgs = arrayOf<Any>(count, required)
        )
    } else {
        stringResource(resource = CommonRes.string.music_status_unknown)
    }

    Row(
        modifier = modifier.fillMaxWidth(),
        horizontalArrangement = Arrangement.spacedBy(space = 8.dp),
        verticalAlignment = Alignment.CenterVertically
    ) {
        Box(modifier = Modifier.weight(weight = 1f)) {
            Surface(
                shape = RoundedCornerShape(size = 20.dp),
                color = MaterialTheme.colorScheme.surfaceContainerHigh
            ) {
                Row(
                    modifier = Modifier.padding(horizontal = 10.dp, vertical = 5.dp),
                    horizontalArrangement = Arrangement.spacedBy(space = 5.dp),
                    verticalAlignment = Alignment.CenterVertically
                ) {
                    Icon(
                        painter = painterResource(resource = Res.drawable.ic_player_headphones),
                        contentDescription = null,
                        modifier = Modifier.size(size = 14.dp),
                        tint = MaterialTheme.colorScheme.secondary
                    )
                    MText(
                        text = soundName,
                        fontSize = 10.sp,
                        maxLines = 1,
                        overflow = TextOverflow.Ellipsis
                    )
                }
            }
        }
        TextButton(onClick = onVotingClick) {
            MText(
                text = if (count != null && required != null && required > 0) votingStatus else
                    stringResource(resource = CommonRes.string.music_status_votes) + " · " + votingStatus,
                color = MaterialTheme.colorScheme.secondary,
                fontSize = 10.sp,
                textAlign = TextAlign.End
            )
        }
    }
}

@Preview(showBackground = true)
@Composable
private fun CurrentTrackSettingsSummaryPreview() {
    MelodiasMarioTheme {
        CurrentTrackSettingsSummary(
            musicStatus = MusicStatusUiState(soundProfile = MusicSoundProfile.Flat, voteSkip = true),
            currentTrack = CurrentTrack(skipVoteCount = 1, skipVotesRequired = 3),
            onVotingClick = {}
        )
    }
}
