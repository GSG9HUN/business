package com.dc.melodiasmario.core.commonui.feedback.model

/**
 * Represents toast data shared between application layers.
 *
 * @property message Message.
 * @property type Type.
 * @property durationMillis Duration millis.
 * @property operation Local success that may also arrive via SignalR.
 * @property eventName Original business name for a realtime notice.
 */
data class MToastData(
    val message: String,
    val type: MToastType,
    val durationMillis: Long = 3000,
    val operation: ToastOperation? = null,
    val eventName: String? = null
)
