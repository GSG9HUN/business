package com.dc.melodiasmario.core.realtime.playback

/** Screen observers need the queue and bot presence. Notifications need only playback. */
enum class PlaybackAudience {
    Screen,
    Notification
}
