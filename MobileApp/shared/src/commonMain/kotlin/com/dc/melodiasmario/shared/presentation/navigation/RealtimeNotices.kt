package com.dc.melodiasmario.shared.presentation.navigation

import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.rememberUpdatedState
import androidx.lifecycle.Lifecycle
import androidx.lifecycle.compose.LocalLifecycleOwner
import androidx.lifecycle.repeatOnLifecycle
import com.dc.melodiasmario.core.common.navigation.AppRoute
import com.dc.melodiasmario.core.common.navigation.guildIdOrNull
import com.dc.melodiasmario.core.commonui.feedback.model.MToastData
import com.dc.melodiasmario.core.commonui.feedback.model.MToastType
import com.dc.melodiasmario.core.commonui.feedback.state.MToastHostState
import com.dc.melodiasmario.core.domain.realtime.usecase.ObserveRealtimeNoticesUseCase
import com.dc.melodiasmario.core.model.realtime.RealtimeEventNames
import com.dc.melodiasmario.core.model.realtime.RealtimeNotice
import com.dc.melodiasmario.shared.generated.resources.Res
import com.dc.melodiasmario.shared.generated.resources.realtime_audio_effect_presets_changed
import com.dc.melodiasmario.shared.generated.resources.realtime_audio_effects_changed
import com.dc.melodiasmario.shared.generated.resources.realtime_bot_joined_voice_channel
import com.dc.melodiasmario.shared.generated.resources.realtime_bot_left_voice_channel
import com.dc.melodiasmario.shared.generated.resources.realtime_bot_voice_user_count_changed
import com.dc.melodiasmario.shared.generated.resources.realtime_current_track_changed
import com.dc.melodiasmario.shared.generated.resources.realtime_favorites_changed
import com.dc.melodiasmario.shared.generated.resources.realtime_guild_access_changed
import com.dc.melodiasmario.shared.generated.resources.realtime_guild_bot_status_changed
import com.dc.melodiasmario.shared.generated.resources.realtime_guild_list_changed
import com.dc.melodiasmario.shared.generated.resources.realtime_guild_membership_changed
import com.dc.melodiasmario.shared.generated.resources.realtime_playback_load_failed
import com.dc.melodiasmario.shared.generated.resources.realtime_playback_paused
import com.dc.melodiasmario.shared.generated.resources.realtime_playback_position_changed
import com.dc.melodiasmario.shared.generated.resources.realtime_playback_previous_started
import com.dc.melodiasmario.shared.generated.resources.realtime_playback_restarted
import com.dc.melodiasmario.shared.generated.resources.realtime_playback_resumed
import com.dc.melodiasmario.shared.generated.resources.realtime_playback_snapshot_changed
import com.dc.melodiasmario.shared.generated.resources.realtime_playback_started
import com.dc.melodiasmario.shared.generated.resources.realtime_playback_stopped
import com.dc.melodiasmario.shared.generated.resources.realtime_playlist_created
import com.dc.melodiasmario.shared.generated.resources.realtime_playlist_deleted
import com.dc.melodiasmario.shared.generated.resources.realtime_playlist_tracks_changed
import com.dc.melodiasmario.shared.generated.resources.realtime_playlist_updated
import com.dc.melodiasmario.shared.generated.resources.realtime_queue_cleared
import com.dc.melodiasmario.shared.generated.resources.realtime_queue_item_claimed
import com.dc.melodiasmario.shared.generated.resources.realtime_queue_item_moved
import com.dc.melodiasmario.shared.generated.resources.realtime_queue_item_removed
import com.dc.melodiasmario.shared.generated.resources.realtime_queue_items_added
import com.dc.melodiasmario.shared.generated.resources.realtime_queue_shuffled
import com.dc.melodiasmario.shared.generated.resources.realtime_queue_snapshot_changed
import com.dc.melodiasmario.shared.generated.resources.realtime_repeat_mode_changed
import com.dc.melodiasmario.shared.generated.resources.realtime_server_settings_changed
import com.dc.melodiasmario.shared.generated.resources.realtime_volume_changed
import kotlinx.coroutines.flow.filter
import kotlinx.coroutines.flow.mapNotNull
import org.jetbrains.compose.resources.StringResource
import org.jetbrains.compose.resources.getString
import org.koin.compose.koinInject

/** One foreground collector survives navigation between screens of the same guild. */
@Composable
internal fun RealtimeNotices(route: AppRoute, toastHostState: MToastHostState, isAppForeground: () -> Boolean) {
    if (route == AppRoute.Login) {
        return
    }

    val lifecycle = LocalLifecycleOwner.current.lifecycle
    val guildId = route.guildIdOrNull()
    val observeRealtimeNotices = koinInject<ObserveRealtimeNoticesUseCase>()
    val foreground = rememberUpdatedState(newValue = isAppForeground)

    LaunchedEffect(lifecycle, guildId, toastHostState, observeRealtimeNotices) {
        lifecycle.repeatOnLifecycle(Lifecycle.State.STARTED) {
            observeRealtimeNotices(guildId = guildId).filter { foreground.value() }
                .mapNotNull { notice -> noticeFor(notice = notice) }
                .collect { toast -> toastHostState.showToast(toast = toast) }
        }
    }
}

private suspend fun noticeFor(notice: RealtimeNotice): MToastData? {
    val eventName = notice.eventName
    val resource = messages[eventName] ?: return null
    val failed = eventName == RealtimeEventNames.PLAYBACK_LOAD_FAILED

    return MToastData(
        message = getString(resource = resource),
        type = if (failed) MToastType.Error else MToastType.Info,
        durationMillis = if (failed) 3000L else 1600L,
        notice = notice
    )
}

/** Use the same translation when an unambiguous local success arrives first. */
internal suspend fun noticeMessage(toast: MToastData): String {
    val eventName = toast.operation?.events?.singleOrNull() ?: return toast.message
    val resource = messages[eventName] ?: return toast.message

    return getString(resource = resource)
}

private val messages: Map<String, StringResource> = mapOf(
    RealtimeEventNames.PLAYBACK_SNAPSHOT_CHANGED to Res.string.realtime_playback_snapshot_changed,
    RealtimeEventNames.VOLUME_CHANGED to Res.string.realtime_volume_changed,
    RealtimeEventNames.CURRENT_TRACK_CHANGED to Res.string.realtime_current_track_changed,
    RealtimeEventNames.PLAYBACK_STARTED to Res.string.realtime_playback_started,
    RealtimeEventNames.PLAYBACK_PAUSED to Res.string.realtime_playback_paused,
    RealtimeEventNames.PLAYBACK_RESUMED to Res.string.realtime_playback_resumed,
    RealtimeEventNames.PLAYBACK_RESTARTED to Res.string.realtime_playback_restarted,
    RealtimeEventNames.PLAYBACK_STOPPED to Res.string.realtime_playback_stopped,
    RealtimeEventNames.PLAYBACK_PREVIOUS_STARTED to Res.string.realtime_playback_previous_started,
    RealtimeEventNames.REPEAT_MODE_CHANGED to Res.string.realtime_repeat_mode_changed,
    RealtimeEventNames.PLAYBACK_POSITION_CHANGED to Res.string.realtime_playback_position_changed,
    RealtimeEventNames.PLAYBACK_LOAD_FAILED to Res.string.realtime_playback_load_failed,
    RealtimeEventNames.QUEUE_SNAPSHOT_CHANGED to Res.string.realtime_queue_snapshot_changed,
    RealtimeEventNames.QUEUE_ITEMS_ADDED to Res.string.realtime_queue_items_added,
    RealtimeEventNames.QUEUE_ITEM_REMOVED to Res.string.realtime_queue_item_removed,
    RealtimeEventNames.QUEUE_CLEARED to Res.string.realtime_queue_cleared,
    RealtimeEventNames.QUEUE_SHUFFLED to Res.string.realtime_queue_shuffled,
    RealtimeEventNames.QUEUE_ITEM_MOVED to Res.string.realtime_queue_item_moved,
    RealtimeEventNames.QUEUE_ITEM_CLAIMED to Res.string.realtime_queue_item_claimed,
    RealtimeEventNames.GUILD_BOT_STATUS_CHANGED to Res.string.realtime_guild_bot_status_changed,
    RealtimeEventNames.BOT_JOINED_VOICE_CHANNEL to Res.string.realtime_bot_joined_voice_channel,
    RealtimeEventNames.BOT_LEFT_VOICE_CHANNEL to Res.string.realtime_bot_left_voice_channel,
    RealtimeEventNames.BOT_VOICE_USER_COUNT_CHANGED to Res.string.realtime_bot_voice_user_count_changed,
    RealtimeEventNames.AUDIO_EFFECTS_CHANGED to Res.string.realtime_audio_effects_changed,
    RealtimeEventNames.AUDIO_EFFECT_PRESETS_CHANGED to Res.string.realtime_audio_effect_presets_changed,
    RealtimeEventNames.SERVER_SETTINGS_CHANGED to Res.string.realtime_server_settings_changed,
    RealtimeEventNames.PLAYLIST_CREATED to Res.string.realtime_playlist_created,
    RealtimeEventNames.PLAYLIST_UPDATED to Res.string.realtime_playlist_updated,
    RealtimeEventNames.PLAYLIST_DELETED to Res.string.realtime_playlist_deleted,
    RealtimeEventNames.PLAYLIST_TRACKS_CHANGED to Res.string.realtime_playlist_tracks_changed,
    RealtimeEventNames.FAVORITES_CHANGED to Res.string.realtime_favorites_changed,
    RealtimeEventNames.GUILD_LIST_CHANGED to Res.string.realtime_guild_list_changed,
    RealtimeEventNames.GUILD_MEMBERSHIP_CHANGED to Res.string.realtime_guild_membership_changed,
    RealtimeEventNames.GUILD_ACCESS_CHANGED to Res.string.realtime_guild_access_changed
)
