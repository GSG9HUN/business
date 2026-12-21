package com.dc.melodiasmario.core.presentation.realtime

import com.dc.melodiasmario.core.model.realtime.MobileRealtimeEventNames
import com.dc.melodiasmario.core.model.realtime.RealtimeEvent
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.conflate
import kotlinx.coroutines.flow.filter

/** Only live sound and guild preferences affect the detailed music status. */
fun Flow<RealtimeEvent>.musicStatusChanges(): Flow<RealtimeEvent> {
    return filter { event ->
        event.eventName == MobileRealtimeEventNames.AudioEffectsChanged
            || event.eventName == MobileRealtimeEventNames.ServerSettingsChanged
    }.conflate()
}
