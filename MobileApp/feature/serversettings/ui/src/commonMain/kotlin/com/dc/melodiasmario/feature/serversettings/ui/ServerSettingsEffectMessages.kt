package com.dc.melodiasmario.feature.serversettings.ui

import androidx.compose.runtime.Composable
import com.dc.melodiasmario.core.commonui.feedback.model.MToastData
import com.dc.melodiasmario.core.commonui.feedback.model.MToastType
import com.dc.melodiasmario.core.presentation.feedback.FeedbackOperation
import com.dc.melodiasmario.feature.serversettings.generated.resources.Res
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_failed
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_saved
import com.dc.melodiasmario.feature.serversettings.generated.resources.ss_unknown
import com.dc.melodiasmario.feature.serversettings.presentation.ServerSettingsEffect
import org.jetbrains.compose.resources.stringResource

/** Resolves terminal settings feedback using the established effect message helpers. */
internal data class ServerSettingsEffectMessages(
    private val saved: String,
    private val failed: String,
    private val unknown: String
) {

    /** Maps terminal effects to shared toasts; navigation is handled by the route. */
    fun toastDataFor(effect: ServerSettingsEffect.Message): MToastData = when (effect) {
        ServerSettingsEffect.Message.Saved -> success(message = saved, operation = FeedbackOperation.Settings)
        ServerSettingsEffect.Message.Failed -> error(message = failed)
        ServerSettingsEffect.Message.OutcomeUnknown -> warning(message = unknown)
    }

    private fun success(message: String, operation: FeedbackOperation?): MToastData = MToastData(
        message = message,
        type = MToastType.Success,
        operation = operation
    )

    private fun error(message: String): MToastData = MToastData(message = message, type = MToastType.Error)

    private fun warning(message: String): MToastData = MToastData(message = message, type = MToastType.Warning)
}

/** Loads feedback strings in the active locale. */
@Composable
internal fun serverSettingsEffectMessages(): ServerSettingsEffectMessages = ServerSettingsEffectMessages(
    saved = stringResource(resource = Res.string.ss_saved),
    failed = stringResource(resource = Res.string.ss_failed),
    unknown = stringResource(resource = Res.string.ss_unknown)
)
