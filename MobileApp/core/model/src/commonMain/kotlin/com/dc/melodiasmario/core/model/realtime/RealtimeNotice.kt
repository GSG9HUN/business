package com.dc.melodiasmario.core.model.realtime

/**
 * A foreground notification after stream validation. Independent changes have no operation origin.
 *
 * @property eventName Published business name, independent of the SignalR callback.
 * @property originOperationId Client operation ID shared with the local success, if available.
 */
data class RealtimeNotice(val eventName: String, val originOperationId: String? = null)
