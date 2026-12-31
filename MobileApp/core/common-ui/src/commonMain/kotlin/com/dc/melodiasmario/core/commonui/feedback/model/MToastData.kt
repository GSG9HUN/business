package com.dc.melodiasmario.core.commonui.feedback.model

import com.dc.melodiasmario.core.model.realtime.RealtimeNotice
import com.dc.melodiasmario.core.presentation.feedback.FeedbackOperation

/**
 * Represents toast data shared between application layers.
 *
 * @property message Message.
 * @property type Type.
 * @property durationMillis Duration millis.
 * @property operation Local success that may also arrive via SignalR.
 * @property notice Validated realtime change, absent for local feedback.
 */
data class MToastData(
    val message: String,
    val type: MToastType,
    val durationMillis: Long = 3000,
    val operation: FeedbackOperation? = null,
    val notice: RealtimeNotice? = null
)
