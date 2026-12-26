package com.dc.melodiasmario.shared.presentation.navigation

import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.rememberUpdatedState
import com.dc.melodiasmario.core.common.navigation.AppRoute
import com.dc.melodiasmario.core.commonui.feedback.model.MToastData
import com.dc.melodiasmario.core.commonui.feedback.model.MToastType
import com.dc.melodiasmario.core.commonui.feedback.state.MToastHostState
import com.dc.melodiasmario.core.domain.playbackmonitor.usecase.ObservePlaybackChangesUseCase
import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEventNames
import com.dc.melodiasmario.shared.generated.resources.Res
import com.dc.melodiasmario.shared.generated.resources.realtime_audio_effects_changed
import com.dc.melodiasmario.shared.generated.resources.realtime_playback_paused
import com.dc.melodiasmario.shared.generated.resources.realtime_playback_restarted
import com.dc.melodiasmario.shared.generated.resources.realtime_playback_resumed
import com.dc.melodiasmario.shared.generated.resources.realtime_queue_cleared
import com.dc.melodiasmario.shared.generated.resources.realtime_queue_item_moved
import com.dc.melodiasmario.shared.generated.resources.realtime_queue_item_removed
import com.dc.melodiasmario.shared.generated.resources.realtime_queue_items_added
import com.dc.melodiasmario.shared.generated.resources.realtime_queue_shuffled
import com.dc.melodiasmario.shared.generated.resources.realtime_volume_changed
import kotlinx.coroutines.flow.filter
import kotlinx.coroutines.flow.map
import kotlinx.coroutines.flow.mapNotNull
import org.jetbrains.compose.resources.stringResource
import org.koin.compose.koinInject

/**
 * Displays confirmed playback operations while the application
 * is in the foreground.
 */
@Composable
internal fun PlaybackNotices(route: AppRoute, toastHostState: MToastHostState, isAppForeground: () -> Boolean) {
    val guildId = when (route) {
        is AppRoute.CurrentTrack -> route.guildId
        is AppRoute.Queue -> route.guildId
        is AppRoute.Discovery -> route.guildId
        is AppRoute.RemoveSong -> route.guildId
        is AppRoute.AudioEffect -> route.guildId
        else -> return
    }

    val observe = koinInject<ObservePlaybackChangesUseCase>()
    val foreground = rememberUpdatedState(newValue = isAppForeground)
    val messages = rememberUpdatedState(newValue = playbackNoticeMessages())

    LaunchedEffect(guildId, toastHostState, observe) {
        observe(guildId = guildId)
            .filter { foreground.value() }
            .mapNotNull { eventName -> messages.value[eventName] }
            .map { message -> MToastData(message = message, type = MToastType.Info) }
            .collect { toast -> toastHostState.showToast(toast = toast) }
    }
}

/**
 * Resolves supported realtime business operations
 * to localized notification messages.
 */
@Composable
private fun playbackNoticeMessages(): Map<String, String> {
    return mapOf(
        MobileRealtimeEventNames.QUEUE_SHUFFLED to stringResource(resource = Res.string.realtime_queue_shuffled),

        MobileRealtimeEventNames.QUEUE_ITEMS_ADDED to stringResource(resource = Res.string.realtime_queue_items_added),

        MobileRealtimeEventNames.QUEUE_ITEM_REMOVED to stringResource(resource = Res.string.realtime_queue_item_removed),

        MobileRealtimeEventNames.QUEUE_ITEM_MOVED to stringResource(resource = Res.string.realtime_queue_item_moved),

        MobileRealtimeEventNames.QUEUE_CLEARED to stringResource(resource = Res.string.realtime_queue_cleared),

        MobileRealtimeEventNames.PLAYBACK_PAUSED to stringResource(resource = Res.string.realtime_playback_paused),

        MobileRealtimeEventNames.PLAYBACK_RESUMED to stringResource(resource = Res.string.realtime_playback_resumed),

        MobileRealtimeEventNames.PLAYBACK_RESTARTED to stringResource(resource = Res.string.realtime_playback_restarted),

        MobileRealtimeEventNames.VOLUME_CHANGED to stringResource(resource = Res.string.realtime_volume_changed),

        MobileRealtimeEventNames.AUDIO_EFFECTS_CHANGED to stringResource(resource = Res.string.realtime_audio_effects_changed)
    )
}
