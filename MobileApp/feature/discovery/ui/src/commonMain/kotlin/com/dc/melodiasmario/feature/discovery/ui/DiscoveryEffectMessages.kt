package com.dc.melodiasmario.feature.discovery.ui

import androidx.compose.runtime.Composable
import com.dc.melodiasmario.core.commonui.feedback.model.MToastData
import com.dc.melodiasmario.core.commonui.feedback.model.MToastType
import com.dc.melodiasmario.core.presentation.feedback.FeedbackOperation
import com.dc.melodiasmario.feature.discovery.generated.resources.Res
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_added
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_failed
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_playback_changed
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_removed
import com.dc.melodiasmario.feature.discovery.generated.resources.discovery_unknown
import com.dc.melodiasmario.feature.discovery.presentation.DiscoveryEffect
import org.jetbrains.compose.resources.stringResource

/** Maps terminal discovery effects to localized shared toast data. */
internal data class DiscoveryEffectMessages(
    private val added: String,
    private val removed: String,
    private val playbackChanged: String,
    private val failed: String,
    private val outcomeUnknown: String
) {

    /** Returns feedback using the same helpers as the other feature effect-message classes. */
    fun toastDataFor(effect: DiscoveryEffect.Message): MToastData = when (effect) {
        DiscoveryEffect.Message.Added -> success(message = added, operation = FeedbackOperation.Add)
        DiscoveryEffect.Message.Removed -> success(message = removed, operation = FeedbackOperation.Favorites)
        is DiscoveryEffect.Message.PlaybackChanged -> success(message = playbackChanged, operation = FeedbackOperation.fromCommand(commandType = effect.commandType))
        DiscoveryEffect.Message.Failed -> error(message = failed)
        DiscoveryEffect.Message.OutcomeUnknown -> warning(message = outcomeUnknown)
    }

    private fun success(message: String, operation: FeedbackOperation?): MToastData = MToastData(
        message = message,
        type = MToastType.Success,
        operation = operation
    )

    private fun error(message: String): MToastData = MToastData(
        message = message,
        type = MToastType.Error
    )

    private fun warning(message: String): MToastData = MToastData(
        message = message,
        type = MToastType.Warning
    )
}

/** Resolves discovery feedback strings for the current locale. */
@Composable
internal fun discoveryEffectMessages(): DiscoveryEffectMessages = DiscoveryEffectMessages(
    added = stringResource(resource = Res.string.discovery_added),
    removed = stringResource(resource = Res.string.discovery_removed),
    playbackChanged = stringResource(resource = Res.string.discovery_playback_changed),
    failed = stringResource(resource = Res.string.discovery_failed),
    outcomeUnknown = stringResource(resource = Res.string.discovery_unknown)
)
