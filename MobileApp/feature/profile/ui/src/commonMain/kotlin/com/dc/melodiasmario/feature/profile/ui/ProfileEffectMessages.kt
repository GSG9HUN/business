package com.dc.melodiasmario.feature.profile.ui

import androidx.compose.runtime.Composable
import com.dc.melodiasmario.core.commonui.feedback.model.MToastData
import com.dc.melodiasmario.core.commonui.feedback.model.MToastType
import com.dc.melodiasmario.feature.profile.generated.resources.Res
import com.dc.melodiasmario.feature.profile.generated.resources.profile_logout_failed
import com.dc.melodiasmario.feature.profile.generated.resources.profile_logout_success
import com.dc.melodiasmario.feature.profile.generated.resources.profile_save_failed
import com.dc.melodiasmario.feature.profile.generated.resources.profile_save_success
import com.dc.melodiasmario.feature.profile.presentation.ProfileEffect
import org.jetbrains.compose.resources.stringResource

/** Resolves profile feedback independently from navigation and platform actions. */
internal data class ProfileEffectMessages(
    private val saved: String,
    private val saveFailed: String,
    private val logoutSucceeded: String,
    private val logoutFailed: String
) {

    /** Maps every message effect to a non-null toast. */
    fun toastDataFor(effect: ProfileEffect.Message): MToastData = when (effect) {
        ProfileEffect.Message.SettingsSaved -> success(message = saved)
        ProfileEffect.Message.SettingsSavedFailed -> error(message = saveFailed)
        ProfileEffect.Message.LogoutSuccess -> success(message = logoutSucceeded)
        ProfileEffect.Message.LogoutFailed -> error(message = logoutFailed)
    }

    private fun success(message: String): MToastData = MToastData(message = message, type = MToastType.Success)

    private fun error(message: String): MToastData = MToastData(message = message, type = MToastType.Error)
}

/** Resolves profile feedback strings for the current locale. */
@Composable
internal fun profileEffectMessages(): ProfileEffectMessages = ProfileEffectMessages(
    saved = stringResource(resource = Res.string.profile_save_success),
    saveFailed = stringResource(resource = Res.string.profile_save_failed),
    logoutSucceeded = stringResource(resource = Res.string.profile_logout_success),
    logoutFailed = stringResource(resource = Res.string.profile_logout_failed)
)
