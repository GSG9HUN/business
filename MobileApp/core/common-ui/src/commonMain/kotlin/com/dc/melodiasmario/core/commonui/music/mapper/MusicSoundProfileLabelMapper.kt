package com.dc.melodiasmario.core.commonui.music.mapper

import androidx.compose.runtime.Composable
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.Res
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_sound_bass_heavy
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_sound_bass_light
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_sound_custom
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_sound_flat
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_sound_nightcore
import com.dc.melodiasmario.core.commonui.designsystem.generated.resources.music_status_unknown
import com.dc.melodiasmario.core.model.audioeffect.MusicSoundProfile
import org.jetbrains.compose.resources.stringResource

/** Localizes the prepared profile identity consistently in sheets and compact player summaries. */
@Composable
fun musicSoundProfileLabel(profile: MusicSoundProfile): String = stringResource(
    resource = when (profile) {
        MusicSoundProfile.Flat -> Res.string.music_status_sound_flat
        MusicSoundProfile.BassLight -> Res.string.music_status_sound_bass_light
        MusicSoundProfile.BassHeavy -> Res.string.music_status_sound_bass_heavy
        MusicSoundProfile.Nightcore -> Res.string.music_status_sound_nightcore
        MusicSoundProfile.Custom -> Res.string.music_status_sound_custom
        MusicSoundProfile.Unknown -> Res.string.music_status_unknown
    }
)
