package com.dc.melodiasmario.core.commonui.music.model

/** A localized fact rendered as a start-aligned label and end-aligned value. */
data class MMusicStatusDetail(
    /** Localized fact name. */
    val label: String,
    /** Localized or formatted confirmed value. */
    val value: String
)
