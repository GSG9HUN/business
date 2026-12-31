package com.dc.melodiasmario.feature.audioeffect.presentation

import com.dc.melodiasmario.core.model.audioeffect.MusicSoundProfile
import com.dc.melodiasmario.feature.audioeffect.presentation.model.AudioEffectControl
import com.dc.melodiasmario.feature.audioeffect.presentation.model.AudioEffectsTab

/** User intentions for basic sound, advanced settings, and guild-local presets. */
sealed interface AudioEffectsEvent {

    /** Opens the read-only HTML-style music status panel. */
    data object MusicStatusClicked : AudioEffectsEvent

    /** Dismisses music status without changing playback. */
    data object MusicStatusDismissed : AudioEffectsEvent

    /** Opens the selected guild's independent music settings feature. */
    data object ServerSettingsClicked : AudioEffectsEvent

    /** Loads the destination for the selected guild through the serialized event pipeline. */
    data class LoadAudioEffects(val guildId: String) : AudioEffectsEvent

    /** Toggles playback from the current-track strip. */
    data object PlayPauseClicked : AudioEffectsEvent

    /** Returns directly to Now Playing from the mini-player strip. */
    data object PlayerClicked : AudioEffectsEvent

    /** Leaves the editor through the navigation back stack. */
    data object BackClicked : AudioEffectsEvent

    /** Submits only changed settings as one batch. */
    data object Apply : AudioEffectsEvent

    /** Resets filters without changing player output volume. */
    data object Reset : AudioEffectsEvent

    /** Resets all fifteen EQ gains in the local draft. */
    data object ResetEqualizer : AudioEffectsEvent

    /** Explicitly synchronizes from the active player. */
    data object Refresh : AudioEffectsEvent

    /** Selects a basic, advanced or custom-preset view. */
    data class TabSelected(val tab: AudioEffectsTab) : AudioEffectsEvent

    /** Edits playback speed locally. */
    data class SpeedChanged(val value: Float) : AudioEffectsEvent

    /** Edits pitch locally. */
    data class PitchChanged(val value: Float) : AudioEffectsEvent

    /** Replaces the EQ draft with the selected low-frequency curve. */
    data class BassChanged(val decibels: Int) : AudioEffectsEvent

    /** Selects a band without touching the draft. */
    data class EqualizerBandSelected(val index: Int) : AudioEffectsEvent

    /** Edits one zero-based EQ band in half-decibel steps. */
    data class EqualizerChanged(val index: Int, val decibels: Float) : AudioEffectsEvent

    /** Steps from the latest draft value, including repeated presses between recompositions. */
    data class EqualizerStepped(val index: Int, val increase: Boolean) : AudioEffectsEvent

    /** Restores just the EQ draft to the last confirmed settings. */
    data object DiscardEqualizer : AudioEffectsEvent

    /** Submits the changed bands without committing unrelated draft edits. */
    data object ApplyEqualizer : AudioEffectsEvent

    /** Enables or disables one advanced filter in the draft. */
    data class EffectToggled(val control: AudioEffectControl, val enabled: Boolean) : AudioEffectsEvent

    /** Edits the primary parameter while retaining the filter's other values. */
    data class EffectChanged(val control: AudioEffectControl, val value: Float) : AudioEffectsEvent

    /** Applies a built-in profile; Custom and Unknown are display-only states. */
    data class ProfileSelected(val profile: MusicSoundProfile) : AudioEffectsEvent

    /** Applies a guild-local preset by its user-defined name. */
    data class CustomPresetSelected(val name: String) : AudioEffectsEvent

    /** Saves the edited draft without applying it, with optional explicit overwrite. */
    data class SavePreset(val name: String, val overwrite: Boolean) : AudioEffectsEvent

    /** Deletes a guild-local preset after confirmation. */
    data class DeletePreset(val name: String) : AudioEffectsEvent

    /** Loads another ten-item page of guild presets. */
    data class PageSelected(val page: Int) : AudioEffectsEvent
}
