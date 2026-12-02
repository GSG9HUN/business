package com.dc.melodiasmario.feature.login.ui

import com.dc.melodiasmario.core.commonui.feedback.model.MToastData
import com.dc.melodiasmario.core.commonui.feedback.model.MToastType
import com.dc.melodiasmario.feature.login.presentation.LoginEffect

/** Maps login feedback independently from browser and destination navigation. */
internal object LoginEffectMessages {

    /** Maps every login message to a non-null error toast. */
    fun toastDataFor(effect: LoginEffect.Message): MToastData = when (effect) {
        is LoginEffect.Message.ShowError -> error(message = effect.error)
    }

    private fun error(message: String): MToastData = MToastData(message = message, type = MToastType.Error)
}
