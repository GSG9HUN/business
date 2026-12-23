package com.dc.melodiasmario.core.model.currenttrack

enum class QueueTrackState {
    Queued,
    Playing,
    Played,
    Skipped,
    Unknown;

    companion object {
        fun from(value: String): QueueTrackState =
            entries.firstOrNull { it.name == value } ?: Unknown
    }
}
