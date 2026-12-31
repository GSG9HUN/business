package com.dc.melodiasmario.core.commonui.feedback.state

import com.dc.melodiasmario.core.commonui.feedback.model.MToastData
import com.dc.melodiasmario.core.presentation.feedback.OperationFeedback
import kotlinx.coroutines.CoroutineStart
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.channelFlow
import kotlinx.coroutines.launch

/** Wait only for the matching local mutation. Never hold up unrelated feedback or local failures. */
internal fun Flow<MToastData>.pairOperationFeedback(): Flow<MToastData> = channelFlow {
    collect { toast ->
        val notice = toast.notice

        if (notice?.originOperationId == null) {
            send(element = toast)
        } else {
            launch(start = CoroutineStart.UNDISPATCHED) {
                if (!OperationFeedback.consume(notice = notice)) {
                    send(element = toast)
                }
            }
        }
    }
}
